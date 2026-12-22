using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PixelRogueGame : MonoBehaviour
{
    class EnemyState { public GameObject go; public int hp; public int maxHp; public float attack; public float speed; public int type; }
    class ShardState { public GameObject go; public float age; }
    class ShotState { public GameObject go; public EnemyState target; public int damage; public float life; }
    readonly List<ShotState> shots = new List<ShotState>();
    readonly int[] draftIds = new int[3];
    int combo, fireLevel=1, slamLevel=1;
    float comboWindow, qCooldown, eCooldown, dashRecovery=.75f, attackInterval=.32f;

    readonly List<EnemyState> enemies = new List<EnemyState>();
    readonly List<ShardState> shards = new List<ShardState>();
    Transform world;
    Camera cam;
    Rigidbody2D body;
    GameObject hero, slash;
    Sprite heroSprite, enemySprite, tileSprite, shardSprite, slashSprite, ringSprite, moonSprite;
    Texture2D[] textures;
    int hp, maxHp=5, kills, essence, level, damage=1, upgradeChoice=-1;
    float attackTimer, dashTimer, dashCooldown, spawnTimer, hurtTimer, facing=1f, walkTime;
    bool dead;
    string banner="THE ASHEN KEEP";
    int depth=1;
    bool bossActive;
    float shakeTimer,shakePower;
    static readonly Color ink=new Color32(17,18,31,255), stone=new Color32(39,43,62,255), steel=new Color32(72,84,111,255), cyan=new Color32(48,218,211,255), gold=new Color32(255,190,82,255), red=new Color32(240,74,82,255), violet=new Color32(157,109,220,255);

    void Start(){ Application.targetFrameRate=60; cam=Camera.main; if(!cam){var c=new GameObject("Main Camera");c.tag="MainCamera";cam=c.AddComponent<Camera>();} cam.orthographic=true;cam.orthographicSize=5.35f;cam.transform.position=new Vector3(0,0,-10);cam.backgroundColor=new Color32(20,22,39,255);cam.clearFlags=CameraClearFlags.SolidColor; hp=maxHp; CreateArt(); BuildWorld(); }
void CreateArt(){ heroSprite=PixelSprite(16,24,(x,y)=>HeroPixel(x,y));enemySprite=PixelSprite(16,18,(x,y)=>EnemyPixel(x,y));tileSprite=PixelSprite(16,16,(x,y)=>TilePixel(x,y));shardSprite=PixelSprite(12,14,(x,y)=>ShardPixel(x,y));slashSprite=PixelSprite(32,24,(x,y)=>SlashPixel(x,y));ringSprite=PixelSprite(32,32,(x,y)=>RingPixel(x,y));moonSprite=PixelSprite(32,32,(x,y)=>MoonPixel(x,y)); }
    Color HeroPixel(int x,int y){bool head=y>=15&&y<=22&&x>=4&&x<=11;bool torso=y>=7&&y<16&&x>=4&&x<=12;bool cloak=y>=7&&y<=15&&x>=2&&x<=5;bool legs=y>=1&&y<8&&((x>=4&&x<=7)||(x>=9&&x<=12));bool body=head||torso||cloak||legs;if(!body)return Color.clear;if((head&&(y==22||x==4||x==11))||(torso&&(x==4||x==12||y==7))||(legs&&y==1))return ink;if(head){if(y==18&&x>=7&&x<=10)return gold;if(y==21&&x>=5&&x<=10)return steel;return cyan;}if(cloak&&x<=3)return violet;if(torso&&y>=8&&y<=13&&x>=7&&x<=9)return gold;if(legs&&y<=2)return steel;return cyan; }
    Color EnemyPixel(int x,int y){int dx=Math.Abs(x-7);bool head=y>=8&&y<=16&&dx<=Mathf.Min(7,(y>13?10:6));bool body=y>=3&&y<=10&&dx<=6;bool feet=y<4&&((x>=2&&x<=5)||(x>=9&&x<=12));if(!(head||body||feet))return Color.clear;if(dx>=5||y==3||y==16)return ink;if(y>=11&&y<=13&&x>=5&&x<=10)return red;if(y==12&&(x==5||x==10))return gold;if(y>13)return new Color32(255,120,83,255);return red; }
    Color TilePixel(int x,int y){if(y>=14)return new Color32(117,139,164,255);if(y>=12)return new Color32(75,103,128,255);if((x*3+y*5)%17==0)return steel;if((x+y)%11==0)return new Color32(48,54,73,255);return stone;}
    Color ShardPixel(int x,int y){int d=Math.Abs(x-5);if(y>=2&&y<=11&&d<=Mathf.Min(y-1,11-y))return y==11?gold:(d==0?new Color32(255,239,174,255):cyan);return Color.clear;}
    Color SlashPixel(int x,int y){float nx=(x-15.5f)/15f,ny=(y-11.5f)/10f;float r=Mathf.Sqrt(nx*nx+ny*ny);float a=Mathf.Atan2(ny,nx)*Mathf.Rad2Deg;if(a < -55 || a > 55 || r<.58f || r>.94f)return Color.clear;if(r<.67f)return new Color32(255,246,201,245);if(r<.78f)return new Color32(255,214,114,235);return new Color32(255,112,70,210);}

Color RingPixel(int x,int y){float r=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f;if(r>.98f)return Color.clear;if(r>.88f)return new Color32(255,154,79,210);if(r>.68f)return new Color32(105,233,217,180);return new Color32(68,198,201,85);}

Color MoonPixel(int x,int y){float dx=(x-15.5f)/15.5f,dy=(y-15.5f)/15.5f,r=Mathf.Sqrt(dx*dx+dy*dy);if(r>.96f)return Color.clear;if(r>.88f)return new Color32(173,100,105,255);if((x-10)*(x-10)+(y-22)*(y-22)<13||(x-23)*(x-23)+(y-12)*(y-12)<20||(x-20)*(x-20)+(y-25)*(y-25)<8)return new Color32(204,127,111,255);return r>.7f?new Color32(255,205,143,255):new Color32(255,226,166,255);}


    Sprite PixelSprite(int w,int h,Func<int,int,Color> paint){var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;var px=new Color[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)px[y*w+x]=paint(x,y);tex.SetPixels(px);tex.Apply(false,true);Array.Resize(ref textures,(textures==null?0:textures.Length)+1);textures[textures.Length-1]=tex;return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);}
    void BuildWorld(){world=new GameObject("Pixel World").transform;world.SetParent(transform,false);BuildBackground();Platform(-17,-3.8f,34);Platform(-11,-1.0f,4);Platform(-4,0.2f,4);Platform(3,-.65f,4);Platform(9,1.1f,4);Platform(14,-1.2f,3);MakeHero();SpawnEnemy(-8f);SpawnEnemy(8f); }
    SpriteRenderer SpriteObj(string name,Sprite sprite,Vector3 pos,Vector3 scale,int order){var g=new GameObject(name);g.transform.SetParent(world,false);g.transform.position=pos;g.transform.localScale=scale;var sr=g.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;return sr;}
void BuildBackground(){
        SpriteObj("Distant pixel haze",PixelSprite(2,2,(x,y)=>x==y?new Color32(37,40,65,255):new Color32(26,29,50,255)),new Vector3(0,1,3),new Vector3(42,18,1),-20);
        SpriteObj("Blood moon",moonSprite,new Vector3(4.5f,2.2f,2.7f),new Vector3(5.2f,5.2f,1),-18);
        for(int layer=0;layer<2;layer++){
            int count=layer==0?11:8;
            for(int i=0;i<count;i++){
                float x=-19+i*(38f/(count-1));float h=(layer==0?2.8f:4.2f)+((i*7)%5)*.55f;
                SpriteObj(layer==0?"Far keep silhouette":"Broken tower silhouette",PixelSprite(8,8,(px,py)=>px==0||py==0?ink:(layer==0?new Color32(31,36,58,255):new Color32(25,30,50,255))),new Vector3(x,-3.2f+h*.5f,layer==0?1.5f:2.2f),new Vector3(2.2f,h,1),-15+layer);
            }
        }
        for(int i=0;i<14;i++){float x=-18+i*2.7f;var star=SpriteObj("Faint ash mote",PixelSprite(2,2,(a,b)=>Color.white),new Vector3(x,-2.5f+(i*13%28)*.22f,0),Vector3.one*.055f,2);star.color=new Color32(113,142,193,190);}
    }
    void Platform(float x,float y,int width){var g=new GameObject("Stone platform");g.transform.SetParent(world,false);g.transform.position=new Vector3(x+width*.5f,y,0);var sr=g.AddComponent<SpriteRenderer>();sr.sprite=tileSprite;sr.drawMode=SpriteDrawMode.Tiled;sr.tileMode=SpriteTileMode.Continuous;sr.size=new Vector2(width,.8f);sr.sortingOrder=0;var col=g.AddComponent<BoxCollider2D>();col.size=new Vector2(width,.8f);col.offset=new Vector2(0,-.25f);}
    void MakeHero(){hero=new GameObject("Rook");hero.transform.SetParent(world,false);hero.transform.position=new Vector3(-13,-2.7f,0);var sr=hero.AddComponent<SpriteRenderer>();sr.sprite=heroSprite;sr.sortingOrder=10;body=hero.AddComponent<Rigidbody2D>();body.gravityScale=3.7f;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.interpolation=RigidbodyInterpolation2D.Interpolate;var col=hero.AddComponent<BoxCollider2D>();col.size=new Vector2(.58f,.9f);col.offset=new Vector2(0,-.05f);var feet=new GameObject("Boot glow");feet.transform.SetParent(hero.transform,false);feet.transform.localPosition=new Vector3(0,-.48f,.1f);var glow=feet.AddComponent<SpriteRenderer>();glow.sprite=PixelSprite(4,2,(x,y)=>new Color32(58,219,221,130));glow.sortingOrder=8;glow.transform.localScale=new Vector3(.65f,.16f,1);}
void SpawnEnemy(float x){
        int type=kills<3?0:UnityEngine.Random.Range(0,3);
        string enemyName=type==1?"Cinder Brute":type==2?"Gloom Wisp":"Ashling";
        var g=new GameObject(enemyName);g.transform.SetParent(world,false);g.transform.position=new Vector3(x,type==2?-2.1f:-2.78f,0);
        var sr=g.AddComponent<SpriteRenderer>();sr.sprite=enemySprite;sr.sortingOrder=9;
        sr.color=type==1?new Color32(255,151,75,255):type==2?new Color32(183,126,255,255):Color.white;
        g.transform.localScale=Vector3.one*(type==1?1.35f:type==2?.78f:1f);
        var col=g.AddComponent<BoxCollider2D>();col.isTrigger=true;col.size=new Vector2(.7f,.8f);
        int vitality=type==1?4:type==2?1:2;
        enemies.Add(new EnemyState{go=g,hp=vitality,maxHp=vitality,speed=type==1?.8f:type==2?2.35f:UnityEngine.Random.Range(1.25f,1.75f),attack=type==1?.7f:.3f,type=type});
    }
void Update(){
        if(dead){if(Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame)RestartRun();return;}
        if(upgradeChoice>=0){ReadUpgradeInput();return;}
        if(hero==null)return;var k=Keyboard.current;if(k==null)return;
        float input=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
        if(input!=0)facing=Mathf.Sign(input);
        if(hurtTimer>0)hurtTimer-=Time.deltaTime;if(attackTimer>0)attackTimer-=Time.deltaTime;if(comboWindow>0)comboWindow-=Time.deltaTime;
        if(dashCooldown>0)dashCooldown-=Time.deltaTime;if(qCooldown>0)qCooldown-=Time.deltaTime;if(eCooldown>0)eCooldown-=Time.deltaTime;
        bool grounded=Physics2D.Raycast(hero.transform.position+Vector3.down*.44f,Vector2.down,.14f).collider!=null;
        if((k.spaceKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame)&&grounded)body.linearVelocity=new Vector2(body.linearVelocity.x,8.5f);
        if((k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame)&&dashCooldown<=0){dashTimer=.13f;dashCooldown=dashRecovery;}
        float moveSpeed=dashTimer>0?14f:5.8f;if(dashTimer>0)dashTimer-=Time.deltaTime;
        body.linearVelocity=new Vector2(input*moveSpeed,body.linearVelocity.y);walkTime+=Time.deltaTime*Mathf.Abs(input)*10;
        hero.transform.localScale=new Vector3(facing*(1+Mathf.Sin(walkTime)*.025f),1-Mathf.Abs(input)*Mathf.Sin(walkTime)*.025f,1);
        if((k.jKey.wasPressedThisFrame||k.zKey.wasPressedThisFrame)&&attackTimer<=0)Attack();
        if(k.qKey.wasPressedThisFrame&&qCooldown<=0)FireSeeking();if(k.eKey.wasPressedThisFrame&&eCooldown<=0)GroundRupture();
        UpdateShots();UpdateEnemies();UpdateShards();
        spawnTimer-=Time.deltaTime;
        if(kills>=depth*8&&!bossActive&&enemies.Count==0)SpawnBoss();
        else if(!bossActive&&kills<depth*8&&spawnTimer<=0&&enemies.Count<6){SpawnEnemy(UnityEngine.Random.value<.5f?-17:17);spawnTimer=Mathf.Max(1.35f,2.8f-kills*.045f);}
        Vector3 cp=cam.transform.position;Vector3 follow=new Vector3(Mathf.Clamp(hero.transform.position.x,-11,11),Mathf.Lerp(cp.y,Mathf.Clamp(hero.transform.position.y+.8f,-1.5f,1.8f),Time.deltaTime*4),-10);
        if(shakeTimer>0){shakeTimer-=Time.deltaTime;follow+=(Vector3)(UnityEngine.Random.insideUnitCircle*shakePower);shakePower=Mathf.MoveTowards(shakePower,0,Time.deltaTime*.5f);}cam.transform.position=follow;
    }
void Attack(){
        combo=comboWindow>0?combo%3+1:1;comboWindow=.62f;attackTimer=attackInterval;
        Vector3 center=hero.transform.position+new Vector3(facing*(.78f+combo*.08f),.03f,0);
        var fx=new GameObject("Pixel combo slash");fx.transform.SetParent(world,false);fx.transform.position=center+Vector3.forward*.1f;
        fx.transform.localScale=new Vector3(facing*(1.55f+combo*.12f),1.2f+combo*.08f,1);
        var sr=fx.AddComponent<SpriteRenderer>();sr.sprite=slashSprite;sr.sortingOrder=20;sr.color=combo==3?new Color32(255,225,146,255):Color.white;Destroy(fx,.14f);
        for(int i=enemies.Count-1;i>=0;i--){var e=enemies[i];Vector2 d=e.go.transform.position-center;if(d.x*facing>-.05f&&Mathf.Abs(d.x)<1.48f+combo*.12f&&Mathf.Abs(d.y)<.78f+combo*.04f)DamageEnemy(e,damage+(combo==3?1:0),combo==3?.38f:.12f);}
    }

void FireSeeking(){
        EnemyState target=null;float best=12f*12f;
        foreach(var e in enemies)if(e.go){float d=(e.go.transform.position-hero.transform.position).sqrMagnitude;if(d<best){best=d;target=e;}}
        if(target==null)return;qCooldown=4.2f;
        Vector3 origin=hero.transform.position+Vector3.up*.25f+Vector3.right*facing*.5f;
        var sr=SpriteObj("Seeking ember",shardSprite,origin,Vector3.one*1.08f,18);
        sr.color=new Color32(255,135,57,255);
        var halo=SpriteObj("Seeking ember glow",ringSprite,origin+Vector3.forward*.03f,Vector3.one*1.72f,17);
        halo.color=new Color32(255,104,48,145);
        halo.transform.SetParent(sr.transform,true);
        shots.Add(new ShotState{go=sr.gameObject,target=target,damage=fireLevel+1,life=2.6f});
    }
    void UpdateShots(){
        for(int i=shots.Count-1;i>=0;i--){
            var shot=shots[i];if(!shot.go){shots.RemoveAt(i);continue;}shot.life-=Time.deltaTime;
            if(shot.target==null||!shot.target.go){shot.target=null;float best=144f;foreach(var e in enemies)if(e.go){float d=(e.go.transform.position-shot.go.transform.position).sqrMagnitude;if(d<best){best=d;shot.target=e;}}}
            if(shot.target!=null){Vector2 dir=(shot.target.go.transform.position-shot.go.transform.position).normalized;shot.go.transform.position+=(Vector3)(dir*10f*Time.deltaTime);shot.go.transform.Rotate(0,0,480*Time.deltaTime);if(Vector2.Distance(shot.go.transform.position,shot.target.go.transform.position)<.5f){DamageEnemy(shot.target,shot.damage,.22f);Destroy(shot.go);shots.RemoveAt(i);continue;}}
            else shot.go.transform.position+=Vector3.right*facing*8f*Time.deltaTime;
            if(shot.life<=0){Destroy(shot.go);shots.RemoveAt(i);}
        }
    }
    void GroundRupture(){
        eCooldown=7.2f;float radius=2.65f+slamLevel*.18f;
        var fx=SpriteObj("Pixel rupture ring",ringSprite,hero.transform.position+Vector3.forward*.15f,Vector3.one*radius*2f,19);fx.color=new Color32(120,236,226,240);Destroy(fx.gameObject,.2f);
        for(int i=enemies.Count-1;i>=0;i--)if(enemies[i].go&&Vector2.Distance(hero.transform.position,enemies[i].go.transform.position)<=radius)DamageEnemy(enemies[i],slamLevel+1,.48f);
    }
void DamageEnemy(EnemyState enemy,int amount,float knockback){
        int index=enemies.IndexOf(enemy);if(index<0||!enemy.go)return;enemy.hp-=amount;
        var flash=SpriteObj("Pixel hit spark",shardSprite,enemy.go.transform.position+Vector3.forward*.2f,Vector3.one*.32f,22);flash.color=new Color32(255,231,147,255);Destroy(flash.gameObject,.12f);
        shakeTimer=.07f;shakePower=Mathf.Max(shakePower,.035f);
        if(enemy.hp<=0)KillEnemy(index);
        else if(enemy.type!=3)enemy.go.transform.position+=Vector3.right*Mathf.Sign(enemy.go.transform.position.x-hero.transform.position.x)*knockback;
    }

void UpdateEnemies(){
        for(int i=enemies.Count-1;i>=0;i--){var e=enemies[i];if(!e.go){enemies.RemoveAt(i);continue;}
            Vector3 d=hero.transform.position-e.go.transform.position;float size=e.type==3?2.05f:e.type==1?1.35f:e.type==2?.78f:1f;
            e.go.transform.localScale=new Vector3(Mathf.Sign(d.x)*size,size,1);
            if(Mathf.Abs(d.x)>(e.type==3?1.15f:.78f)&&Mathf.Abs(d.y)<2f)e.go.transform.position+=new Vector3(Mathf.Sign(d.x)*e.speed*Time.deltaTime,0,0);
            if(e.type==2)e.go.transform.position+=Vector3.up*Mathf.Sin(Time.time*5f+i)*.006f;
            e.attack-=Time.deltaTime;
            if(Mathf.Abs(d.x)<(e.type==3?1.25f:.72f)&&Mathf.Abs(d.y)<(e.type==3?1.5f:1.1f)&&e.attack<=0){
                if(hurtTimer<=0){hp-=e.type==3?2:1;hurtTimer=.8f;body.linearVelocity=new Vector2(Mathf.Sign(-d.x)*5f,4.5f);shakeTimer=.16f;shakePower=.12f;if(hp<=0){dead=true;banner="THE ROOK HAS FALLEN";}}
                e.attack=e.type==3?1.2f:e.type==1?1.15f:.9f;
            }
        }
    }
void KillEnemy(int i){
        var defeated=enemies[i];bool boss=defeated.type==3;Vector3 p=defeated.go.transform.position;Destroy(defeated.go);enemies.RemoveAt(i);kills++;
        int drops=boss?5:1;for(int n=0;n<drops;n++){var g=new GameObject("Soul pixel");g.transform.SetParent(world,false);g.transform.position=p+new Vector3(UnityEngine.Random.Range(-.55f,.55f),UnityEngine.Random.Range(-.2f,.45f),0);var sr=g.AddComponent<SpriteRenderer>();sr.sprite=shardSprite;sr.sortingOrder=12;sr.color=new Color32(100,238,221,255);shards.Add(new ShardState{go=g});}
        if(boss){bossActive=false;depth++;banner="DEPTH "+depth+"  //  THE HUNT CONTINUES";}
        if(kills%3==0){level++;upgradeChoice=0;for(int j=0;j<3;j++){int id;bool duplicate;do{id=UnityEngine.Random.Range(0,6);duplicate=false;for(int n=0;n<j;n++)if(draftIds[n]==id)duplicate=true;}while(duplicate);draftIds[j]=id;}banner="CHOOSE A MUTATION";}
    }
    void UpdateShards(){for(int i=shards.Count-1;i>=0;i--){var s=shards[i];if(!s.go){shards.RemoveAt(i);continue;}s.age+=Time.deltaTime;s.go.transform.position+=Vector3.up*(Mathf.Sin(s.age*5)*.0015f);Vector3 d=hero.transform.position-s.go.transform.position;if(d.magnitude<.72f){essence++;Destroy(s.go);shards.RemoveAt(i);if(essence%5==0)hp=Mathf.Min(maxHp,hp+1);}}}
void ReadUpgradeInput(){
        var k=Keyboard.current;if(k==null)return;
        int slot=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:k.digit3Key.wasPressedThisFrame?2:-1;if(slot<0)return;
        switch(draftIds[slot]){
            case 0:damage++;banner="TEMPERED EDGE";break;
            case 1:maxHp++;hp=Mathf.Min(maxHp,hp+2);banner="IRON HEART";break;
            case 2:dashRecovery=Mathf.Max(.35f,dashRecovery-.12f);banner="QUICKSTEP";break;
            case 3:fireLevel++;banner="SEEKING FLAME";break;
            case 4:slamLevel++;banner="RUPTURE CORE";break;
            case 5:attackInterval=Mathf.Max(.16f,attackInterval-.035f);banner="SWIFT HAND";break;
        }upgradeChoice=-1;
    }
    string UpgradeTitle(int id){switch(id){case 0:return "Tempered Edge";case 1:return "Iron Heart";case 2:return "Quickstep";case 3:return "Seeking Flame";case 4:return "Rupture Core";default:return "Swift Hand";}}
    string UpgradeBody(int id){switch(id){case 0:return "Melee hits deal +1 damage";case 1:return "+1 max health and heal 2";case 2:return "Dash recovers faster";case 3:return "Seeking ember deals +1 damage";case 4:return "Rupture deals +1 damage";default:return "Melee combo swings faster";}}
void RestartRun(){
        foreach(var e in enemies)if(e.go)Destroy(e.go);foreach(var s in shards)if(s.go)Destroy(s.go);
        enemies.Clear();shards.Clear();shots.Clear();if(world)Destroy(world.gameObject);
        maxHp=5;hp=maxHp;kills=0;essence=0;level=0;damage=1;fireLevel=1;slamLevel=1;depth=1;bossActive=false;shakeTimer=0;shakePower=0;
        dashRecovery=.75f;attackInterval=.32f;combo=0;comboWindow=0;qCooldown=0;eCooldown=0;dead=false;upgradeChoice=-1;attackTimer=0;dashCooldown=0;dashTimer=0;spawnTimer=0;banner="THE ASHEN KEEP";BuildWorld();
    }
void OnGUI(){
        GUI.depth=-100;GUI.color=new Color32(15,17,30,225);GUI.Box(new Rect(14,14,290,96),"");
        GUI.color=new Color32(237,239,246,255);GUI.Label(new Rect(28,19,270,24),"<b>ROOK  /  ASHEN KEEP</b>");
        GUI.color=new Color32(244,78,94,255);GUI.Label(new Rect(28,45,260,22),"VITAL  "+new string('■',Mathf.Clamp(hp,0,12))+new string('□',Mathf.Clamp(maxHp-hp,0,12)));
        GUI.color=new Color32(77,223,216,255);GUI.Label(new Rect(28,72,270,22),"MUTATION "+level+"    SHARDS "+essence+"    KILLS "+kills);
        GUI.color=gold;GUI.Label(new Rect(Screen.width/2-150,18,300,24),"<b>"+banner+"</b>");
        GUI.color=new Color32(226,198,136,255);GUI.Label(new Rect(Screen.width-335,18,320,24),"<b>DEPTH "+depth+"  //  ASHEN KEEP</b>");
        GUI.color=Color.white;GUI.Label(new Rect(Screen.width-335,44,320,48),"Q EMBER  "+(qCooldown<=0?"READY":qCooldown.ToString("0.0")+"s")+"    E RUPTURE  "+(eCooldown<=0?"READY":eCooldown.ToString("0.0")+"s"));
        foreach(var e in enemies)if(e.go&&e.type==3){float width=Mathf.Clamp(e.hp/(float)e.maxHp,0,1);GUI.color=new Color(.05f,.04f,.09f,.9f);GUI.Box(new Rect(Screen.width/2-180,58,360,16),"");GUI.color=new Color32(238,86,66,255);GUI.Box(new Rect(Screen.width/2-177,61,354*width,10),"");GUI.color=Color.white;GUI.Label(new Rect(Screen.width/2-80,76,160,22),"<b>CINDER WARDEN</b>");}
        GUI.Label(new Rect(18,Screen.height-32,900,24),"A / D move    SPACE jump    J / Z combo    SHIFT dash    Q seekfire    E rupture    R restart after defeat");
        if(upgradeChoice>=0){GUI.color=new Color(10/255f,12/255f,24/255f,.96f);GUI.Box(new Rect(Screen.width/2-280,Screen.height/2-110,560,220),"");GUI.color=gold;GUI.Label(new Rect(Screen.width/2-230,Screen.height/2-86,460,28),"<b>CHOOSE A MUTATION</b>");GUI.color=Color.white;for(int i=0;i<3;i++){GUI.Label(new Rect(Screen.width/2-230,Screen.height/2-49+i*48,500,24),"["+(i+1)+"]  <b>"+UpgradeTitle(draftIds[i])+"</b>");GUI.Label(new Rect(Screen.width/2-198,Screen.height/2-28+i*48,460,22),UpgradeBody(draftIds[i]));}}
        if(dead){GUI.color=new Color(10/255f,12/255f,24/255f,.92f);GUI.Box(new Rect(Screen.width/2-210,Screen.height/2-78,420,156),"");GUI.color=gold;GUI.Label(new Rect(Screen.width/2-165,Screen.height/2-42,330,30),"<b>THE KEEP CLAIMS ANOTHER</b>");GUI.color=Color.white;GUI.Label(new Rect(Screen.width/2-165,Screen.height/2-7,340,28),"KILLS  "+kills+"     MUTATIONS  "+level);GUI.Label(new Rect(Screen.width/2-165,Screen.height/2+26,340,28),"Press R to begin again");}
        GUI.color=Color.white;
    }


void SpawnBoss(){
        var g=new GameObject("Cinder Warden");g.transform.SetParent(world,false);g.transform.position=new Vector3(hero.transform.position.x<0?10:-10,-2.55f,0);
        var sr=g.AddComponent<SpriteRenderer>();sr.sprite=enemySprite;sr.sortingOrder=11;sr.color=new Color32(255,109,66,255);
        g.transform.localScale=new Vector3(2.05f,2.05f,1);
        var col=g.AddComponent<BoxCollider2D>();col.isTrigger=true;col.size=new Vector2(.8f,.9f);
        int vitality=18+depth*3;enemies.Add(new EnemyState{go=g,hp=vitality,maxHp=vitality,speed=1f+depth*.08f,attack=.7f,type=3});
        bossActive=true;banner="THE CINDER WARDEN";
    }
}