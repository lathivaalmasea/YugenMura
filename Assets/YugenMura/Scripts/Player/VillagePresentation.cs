using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YugenMura
{
    public sealed partial class VillagePlayer
    {
        static readonly Color Paper = new(.98f,.94f,.86f);
        static readonly Color Linen = new(.88f,.83f,.75f);
        static readonly Color Brass = new(.88f,.73f,.52f);
        static readonly Color Leaf = new(.66f,.79f,.64f);
        static readonly Color Petal = new(.94f,.70f,.67f);
        static readonly Color Ink = new(.123f,.113f,.108f);
        static readonly Color Rule = new(.85f,.72f,.58f,.28f);
        enum ToneStyle { Quiet, Filled, Selected }
        enum Mark { Place, Time, Pause, Sakura, Arrow, Orbit, Dawn, Noon, Dusk, Moon }
        static readonly string[] TimeNames = { "Otomatis", "Pagi", "Siang", "Sore", "Malam" };
        static readonly string[] QualityNames = { "Low", "Medium", "High" };
        static readonly string[] PlaceNotes = {
            "Gerbang desa", "Jalan machiya", "Rumah teh", "Taman dan kolam",
            "Halaman kuil", "Panorama gunung", "Penyeberangan sungai"
        };
        static readonly Mark[] TimeMarks = { Mark.Orbit, Mark.Dawn, Mark.Noon, Mark.Dusk, Mark.Moon };
        readonly List<Texture2D> presentationTextures = new();
        readonly Dictionary<string,float> hovered = new();
        readonly List<string> focusOrder = new();
        GUIStyle plate, drop, sliderThumb, caption, detail, bodyCopy, titleFace, heading, subtitleFace, locationFace, cardFace, destinationFace, actionFace, navFace, center, keyFace;
        Texture2D shade, dim, circle, joystick, knob;
        Texture2D[] icons;
        Rect safe;
        float uiScale, width, height, lastPaint;
        string keyboardFocus, keyboardAction, previewAction;
        bool keyboardMode;
        int touchFrame = -1;

        void InitializePresentation()
        {
            if (plate != null) return;
            plate = Slice(ShapeTexture(7, true));
            drop = Slice(ShapeTexture(9, false));
            sliderThumb=new GUIStyle { fixedWidth=12, fixedHeight=24 };
            caption = Typeface(sans, 12, FontStyle.Bold);
            detail = Typeface(sans, 13);
            bodyCopy = Typeface(sans, 15, wrap: true);
            titleFace = Typeface(serif, 69);
            heading = Typeface(serif, 40);
            subtitleFace = Typeface(serif, 35);
            locationFace = Typeface(serif, 26);
            cardFace = Typeface(serif, 25);
            destinationFace = Typeface(serif, 21);
            actionFace = Typeface(sans, 15, FontStyle.Bold, align: TextAnchor.MiddleLeft);
            navFace = Typeface(sans, 13, FontStyle.Bold, align: TextAnchor.MiddleLeft);
            center = Typeface(sans, 14, FontStyle.Bold, align: TextAnchor.MiddleCenter);
            keyFace = Typeface(sans, 11, FontStyle.Bold, align: TextAnchor.MiddleCenter);
            shade = MakeTexture(128, 2, (x, y) =>
                new Color(.092f,.077f,.065f,.91f*Mathf.Pow(1-x/127f,1.43f)));
            dim = MakeTexture(1, 2, (x,y) => new Color(.065f,.057f,.052f,y==0?.22f:.46f));
            circle = MakeTexture(32, 32, (x,y) =>
                new Color(1,1,1,Mathf.Clamp01(15.35f-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f)))));
            joystick = MakeTexture(64,64,(x,y) =>
            {
                float r=31-Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
                return new Color(1,1,1,Mathf.Lerp(.17f,.58f,Mathf.Clamp01(1.9f-r))*Mathf.Clamp01(r));
            });
            knob = circle;
            icons = new Texture2D[Enum.GetValues(typeof(Mark)).Length];
            for(int i=0;i<icons.Length;i++) icons[i]=DrawGlyph((Mark)i);
        }

        GUIStyle Typeface(Font font, int size, FontStyle weight=FontStyle.Normal, bool wrap=false,
            TextAnchor align=TextAnchor.UpperLeft) =>
            new() { font=font, fontSize=size, fontStyle=weight, alignment=align, wordWrap=wrap };

        Texture2D MakeTexture(int w,int h,Func<int,int,Color> pixel)
        {
            var image=new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++) pixels[y*w+x]=pixel(x,y);
            image.SetPixels(pixels);
            image.Apply(false,true);
            presentationTextures.Add(image);
            return image;
        }

        Texture2D ShapeTexture(float radius,bool stroke)
        {
            const int size=32;
            const float centerPoint=15.5f;
            return MakeTexture(size,size,(x,y) =>
            {
                var corners=new Vector2(Mathf.Max(Mathf.Abs(x-centerPoint)-(centerPoint-radius),0),
                    Mathf.Max(Mathf.Abs(y-centerPoint)-(centerPoint-radius),0));
                float inside=radius-corners.magnitude;
                float alpha=Mathf.Clamp01(inside+.22f);
                return new Color(1,1,1,stroke ? alpha*(1-Mathf.Clamp01(inside-.52f)) : alpha);
            });
        }

        static GUIStyle Slice(Texture2D image) =>
            new() { border=new RectOffset(11,11,11,11), normal={background=image} };

        void OnDestroy()
        {
            foreach(var texture in presentationTextures) Destroy(texture);
            if (arrivalTone) Destroy(arrivalTone);
        }

        void Copy(Rect r,string value,GUIStyle face,Color color)
        {
            if(Event.current.type!=EventType.Repaint) return;
            face.normal.textColor=color;
            GUI.Label(r,value,face);
        }

        void ColorImage(Rect r,Texture2D image,Color tint)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Color before=GUI.color;
            GUI.color=tint;
            GUI.DrawTexture(r,image);
            GUI.color=before;
        }

        void Fill(Rect r,Color color) => ColorImage(r,Texture2D.whiteTexture,color);

        void Card(Rect rect,Color fill,Color border,bool shadow=false)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Color before=GUI.color;
            if(shadow)
            {
                GUI.color=new Color(0,0,0,.27f);
                drop.Draw(new Rect(rect.x,rect.y+4,rect.width,rect.height),GUIContent.none,false,false,false,false);
            }
            GUI.color=fill;
            drop.Draw(rect,GUIContent.none,false,false,false,false);
            GUI.color=border;
            plate.Draw(rect,GUIContent.none,false,false,false,false);
            GUI.color=before;
        }

        void Dot(Vector2 p,float diameter,Color c) =>
            ColorImage(new Rect(p.x-diameter*.5f,p.y-diameter*.5f,diameter,diameter),circle,c);

        void Icon(Mark mark,float x,float y,float size,Color c) =>
            ColorImage(new Rect(x,y,size,size),icons[(int)mark],c);

        Texture2D DrawGlyph(Mark mark)
        {
            const int resolution=42;
            return MakeTexture(resolution,resolution,(x,y) =>
            {
                var p=new Vector2((x+.5f)/resolution,1-(y+.5f)/resolution);
                float ink=0;
                void Add(float distance)=>ink=Mathf.Max(ink,Mathf.Clamp01(.5f-distance*resolution));
                void Segment(float x0,float y0,float x1,float y1)
                {
                    var start=new Vector2(x0,y0);
                    var line=new Vector2(x1-x0,y1-y0);
                    Add((p-start-line*Mathf.Clamp01(Vector2.Dot(p-start,line)/line.sqrMagnitude)).magnitude-.046f);
                }
                float Radius(float a,float b)=>(p-new Vector2(a,b)).magnitude;
                void Disc(float a,float b,float r)=>Add(Radius(a,b)-r);
                void Ring(float a,float b,float r)=>Add(Mathf.Abs(Radius(a,b)-r)-.042f);
                switch(mark)
                {
                    case Mark.Place:
                        Segment(.5f,.10f,.86f,.43f);Segment(.86f,.43f,.5f,.91f);
                        Segment(.5f,.91f,.14f,.43f);Segment(.14f,.43f,.5f,.10f);
                        Disc(.5f,.43f,.087f);
                        break;
                    case Mark.Arrow:
                        Segment(.12f,.50f,.86f,.50f);
                        Segment(.57f,.25f,.86f,.50f);Segment(.86f,.50f,.57f,.75f);
                        break;
                    case Mark.Pause:
                        Segment(.34f,.19f,.34f,.81f);Segment(.66f,.19f,.66f,.81f);
                        break;
                    case Mark.Sakura:
                        for(int i=0;i<5;i++)
                        {
                            float a=i*1.256637f-Mathf.PI*.5f;
                            Disc(.5f+.265f*Mathf.Cos(a),.5f+.265f*Mathf.Sin(a),.148f);
                        }
                        Disc(.5f,.5f,.075f);
                        break;
                    case Mark.Time:
                        Ring(.5f,.5f,.38f);
                        Segment(.5f,.24f,.5f,.52f);Segment(.5f,.52f,.68f,.64f);
                        break;
                    case Mark.Orbit:
                        Ring(.5f,.5f,.32f);
                        Disc(.73f,.26f,.115f);
                        break;
                    case Mark.Moon:
                        Add(Mathf.Max(Radius(.48f,.54f)-.36f,.31f-Radius(.67f,.39f)));
                        break;
                    case Mark.Noon:
                        Ring(.5f,.50f,.20f);
                        for(int i=0;i<8;i++)
                        {
                            float a=i*Mathf.PI/4,dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                            Segment(.5f+dx*.31f,.5f+dy*.31f,.5f+dx*.43f,.5f+dy*.43f);
                        }
                        break;
                    default:
                        float h=mark==Mark.Dawn?.56f:.64f;
                        Add(Mathf.Max(Mathf.Abs(Radius(.5f,h)-.21f)-.045f,p.y-.72f));
                        Segment(.08f,.74f,.92f,.74f);Segment(.26f,.89f,.74f,.89f);
                        break;
                }
                return new Color(1,1,1,ink);
            });
        }

        bool Target(Rect r,string id,ToneStyle tone=ToneStyle.Quiet,bool toolbar=false)
        {
            var evt=Event.current;
            bool navigable=!mobile && (!playing || panel.Length!=0 || photo || cursorMode);
            if(evt.type==EventType.Repaint && navigable) focusOrder.Add(id);
            bool focused=navigable&&keyboardMode&&keyboardFocus==id;
            bool over=!mobile && r.Contains(evt.mousePosition) && navigable;
            if(evt.type==EventType.Repaint)
            {
                hovered.TryGetValue(id,out float blend);
                blend=Mathf.MoveTowards(blend,over||focused?1:0,lastPaint*8);
                hovered[id]=blend;
                var tint=tone switch
                {
                    ToneStyle.Filled=>new Color(.59f,.30f,.26f,.98f),
                    ToneStyle.Selected=>new Color(.30f,.27f,.20f,.98f),
                    _=>new Color(.13f,.115f,.105f,.90f)
                };
                var end=tone==ToneStyle.Filled?new Color(.70f,.40f,.34f,1):new Color(.27f,.22f,.18f,.99f);
                if (!toolbar || blend > .01f || focused)
                    Card(r,toolbar ? new Color(.75f,.58f,.40f,.19f*blend) : Color.Lerp(tint,end,blend),
                        toolbar && !focused ? Color.clear : Color.Lerp(tone==ToneStyle.Selected?Brass:Rule,Brass,focused?1:blend*.66f),tone==ToneStyle.Filled);
                if(focused && !toolbar) Fill(new Rect(r.x+8,r.y+9,2,r.height-18),Brass);
                if(automation && previewAction==id) { previewAction=null; return true; }
            }
            if(keyboardAction==id)
            {
                keyboardAction=null;
                return true;
            }
            if(!mobile) return navigable ? GUI.Button(r,GUIContent.none,GUIStyle.none) : false;
            if(evt.type!=EventType.Repaint || touchFrame==Time.frameCount) return false;
            var screen = Touchscreen.current;
            if(screen==null) return false;
            foreach(var touch in screen.touches)
            {
                if(touch.phase.ReadValue()!=UnityEngine.InputSystem.TouchPhase.Ended) continue;
                Vector2 ToUi(Vector2 point)=>new((point.x-safe.xMin)/uiScale,(safe.yMax-point.y)/uiScale);
                if(!r.Contains(ToUi(touch.position.ReadValue())) || !r.Contains(ToUi(touch.startPosition.ReadValue()))) continue;
                touchFrame=Time.frameCount;
                return true;
            }
            return false;
        }

        bool Button(Rect r,string id,string text,ToneStyle tone=ToneStyle.Quiet,Mark? icon=null)
        {
            var clicked=Target(r,id,tone);
            if(icon.HasValue)
            {
                Icon(icon.Value,r.x+13,r.center.y-7,14,Brass);
                Copy(new Rect(r.x+36,r.y,r.width-45,r.height),text,navFace,Paper);
            }
            else Copy(r,text,center,Paper);
            return clicked;
        }

        void KeyCap(Rect r,string key)
        {
            Card(r,new Color(.89f,.77f,.59f,.95f),new Color(.99f,.89f,.71f,.92f));
            Copy(r,key,keyFace,Ink);
        }

        void ResetPresentationFocus()
        {
            keyboardFocus=null;
            keyboardAction=null;
            keyboardMode=false;
            focusOrder.Clear();
        }

        void NavigatePresentationKeys()
        {
            var e=Event.current;
            if(e.type==EventType.MouseMove || e.type==EventType.MouseDown) keyboardMode=false;
            if(e.type!=EventType.KeyDown || focusOrder.Count==0 || mobile) return;
            int current=focusOrder.IndexOf(keyboardFocus);
            bool forward=e.keyCode is KeyCode.DownArrow or KeyCode.RightArrow or KeyCode.Tab;
            bool backKey=e.keyCode is KeyCode.UpArrow or KeyCode.LeftArrow || (e.keyCode==KeyCode.Tab&&e.shift);
            if(forward || backKey)
            {
                var index=current<0?(backKey?focusOrder.Count-1:0):(current+(backKey?-1:1)+focusOrder.Count)%focusOrder.Count;
                keyboardFocus=focusOrder[index];
                keyboardMode=true;
                e.Use();
            }
            else if(keyboardMode && current>=0 && (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space))
            {
                keyboardAction=keyboardFocus;
                e.Use();
            }
        }

        void OnGUI()
        {
            if (photoFrameHidden) return;
            InitializePresentation();
            safe=Screen.safeArea;
            uiScale=Mathf.Max(.1f,Mathf.Min(safe.width/1000,safe.height/520));
            width=safe.width/uiScale;
            height=safe.height/uiScale;
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.xMin,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(uiScale,uiScale,1));
            if (!photoSaving) NavigatePresentationKeys();
            if(Event.current.type==EventType.Repaint)
            {
                focusOrder.Clear();
                lastPaint=Mathf.Min(Time.unscaledDeltaTime,.04f);
            }
            if(photo) PhotoBar();
            else if(panel=="main") MainMenu();
            else if(panel.Length!=0 && panel!="capture") Modal();
            else if(panel.Length==0) Hud();
            if(noticeUntil>Time.unscaledTime && panel.Length==0 && !photo) Information();
            if(fade>0)Fill(new Rect(-width,-height,width*3,height*3),new Color(.04f,.03f,.03f,fade));
            GUI.matrix=old;
        }

        void MainMenu()
        {
            float x=width*.062f,y=height*.13f;
            ColorImage(new Rect(-3,-2,width*.69f,height+4),shade,Color.white);
            Fill(new Rect(x,y+15,43,1),Brass);
            Icon(Mark.Sakura,x+56,y+6,18,Petal);
            Copy(new Rect(x-3,y+32,522,102),"YŪGEN MURA",titleFace,Paper);
            Copy(new Rect(x+1,y+115,335,48),"Japanese Village",subtitleFace,Paper);
            Copy(new Rect(x+3,y+165,330,24),"A Virtual Reality Experience",detail,Linen);
            var start=new Rect(x,y+215,267,46);
            if(Target(start,"main.start",ToneStyle.Filled)) Begin();
            Copy(new Rect(start.x+17,start.y,start.width-57,start.height),"Mulai Eksplorasi",actionFace,Paper);
            Icon(Mark.Arrow,start.xMax-34,start.center.y-8,16,Paper);
            Fill(new Rect(x,y+287,267,1),Rule);
            if(Button(new Rect(x,y+301,128,37),"main.guide","Panduan")) Open("guide");
            if(Button(new Rect(x+139,y+301,128,37),"main.settings","Pengaturan")) Open("settings");
            if(Button(new Rect(x,y+348,128,37),"main.about","Tentang")) Open("about");
            if(Button(new Rect(x+139,y+348,128,37),"main.exit","Keluar")) QuitFromMenu();
        }

        void QuitFromMenu()
        {
            if(automation) { previewExit=true; return; }
            Application.Quit();
        }

        void PhotoBar()
        {
            if(photoSaving)
            {
                PhotoStatus("Menyimpan foto...", null);
                return;
            }
            if(Button(new Rect(24,21,106,36),"photo.back","Kembali"))
            {
                photo=false;
                UpdateCursor();
            }
            if(Button(new Rect(width-141,21,117,36),"photo.capture","Ambil Foto")) RequestPhoto();
            if (Time.unscaledTime < photoNoticeUntil)
                PhotoStatus(photoStatus, photoLocation);
        }

        void PhotoStatus(string title, string location)
        {
            float cardWidth = Mathf.Min(340, width - 48);
            var rect = new Rect((width - cardWidth) * .5f, 74, cardWidth, location == null ? 37 : 56);
            Card(rect, new Color(.13f,.115f,.105f,.94f), Rule, true);
            Copy(new Rect(rect.x + 12, rect.y + 3, rect.width - 24, 31), title, center, Paper);
            if (location != null)
                Copy(new Rect(rect.x + 12, rect.y + 29, rect.width - 24, 21), location, center, Linen);
        }

        void Open(string next) { back=panel; Show(next); }

        void Modal()
        {
            float w=panel is "destinations" or "settings" or "guide"?660:520;
            float h=panel switch { "destinations"=>388, "settings"=>416, "guide"=>382, "about"=>304, "time"=>312, _=>343 };
            var rect=new Rect((width-w)*.5f,(height-h)*.5f,w,h);
            ColorImage(new Rect(-4,-4,width+8,height+8),dim,Color.white);
            Card(rect,new Color(.112f,.099f,.089f,.966f),Rule,true);
            float x=rect.x+24,y=rect.y+16;
            string name=panel switch
            {
                "destinations"=>"Destinasi", "settings"=>"Pengaturan", "guide"=>"Panduan",
                "about"=>"Tentang", "time"=>"Waktu", _=>"Eksplorasi Dijeda"
            };
            Copy(new Rect(x,y,w-70,54),name,heading,Paper);
            if(panel=="destinations") Icon(Mark.Place,rect.xMax-44,y+21,16,Brass);
            if(panel=="time") Icon(Mark.Time,rect.xMax-44,y+21,16,Brass);
            Fill(new Rect(x,y+57,w-48,1),Rule);
            switch(panel)
            {
                case "destinations": Destinations(rect); break;
                case "time": TimeChoices(rect.x+24,rect.y+92,w-48,false); break;
                case "settings": Preferences(rect); break;
                case "guide": Guide(rect); break;
                case "about": About(rect); break;
                case "pause": Pause(rect); break;
            }
            Fill(new Rect(x,rect.yMax-63,w-48,1),Rule);
            if(Button(new Rect(x,rect.yMax-51,113,35),"modal.back",panel=="pause"?"Lanjutkan":"Kembali")) ClosePresentation();
            if(panel=="destinations")
            {
                Dot(new Vector2(rect.xMax-145,rect.yMax-32),6,Brass);
                Copy(new Rect(rect.xMax-132,rect.yMax-42,111,22),"Lokasi saat ini",detail,Linen);
            }
            if(panel=="time")
            {
                string label=world.timeMode==0?"Siklus desa berlangsung otomatis":"Waktu dikunci ke "+TimeNames[world.timeMode].ToLowerInvariant();
                Copy(new Rect(x+132,rect.yMax-43,w-181,23),label,detail,Linen);
            }
        }

        void ClosePresentation()
        {
            string previous=panel=="pause"?"":back;
            Show(previous);
        }

        void Destinations(Rect area)
        {
            const float gap=9;
            float cardWidth=(area.width-48-2*gap)/3;
            for(int i=0;i<VillageWorld.Places.Length;i++)
            {
                int row=i/3,col=i==6?1:i%3;
                var cell=new Rect(area.x+24+col*(cardWidth+gap),area.y+87+78*row,cardWidth,69);
                bool selected=i==activeSite;
                if(Target(cell,"destination."+i,selected?ToneStyle.Selected:ToneStyle.Quiet)) Go(i);
                Icon(Mark.Place,cell.x+10,cell.y+14,12,selected?Brass:Linen);
                Copy(new Rect(cell.x+30,cell.y+9,cell.width-39,32),VillageWorld.Places[i],destinationFace,Paper);
                Copy(new Rect(cell.x+31,cell.y+43,cell.width-38,18),PlaceNotes[i],detail,Linen);
                if(selected) Dot(new Vector2(cell.xMax-12,cell.yMax-12),5,Brass);
            }
        }

        void TimeChoices(float x,float y,float w,bool compact)
        {
            float cell=(w-(compact?4:3)*8)/(compact?5:4);
            if(!compact)
            {
                var auto=new Rect(x,y,w,44);
                if(Button(auto,"time.0","Siklus otomatis",world.timeMode==0?ToneStyle.Selected:ToneStyle.Quiet,Mark.Orbit)) SelectTime(0);
                if(world.timeMode==0) Dot(new Vector2(auto.xMax-18,auto.center.y),6,Brass);
                y+=61;
            }
            for(int i=compact?0:1;i<TimeNames.Length;i++)
            {
                var r=new Rect(x+(i-(compact?0:1))*(cell+8),y,cell,compact?41:72);
                bool selected=world.timeMode==i;
                if(Target(r,"time."+i,selected?ToneStyle.Selected:ToneStyle.Quiet))SelectTime(i);
                if(!compact) Icon(TimeMarks[i],r.center.x-9,r.y+8,18,selected?Brass:Linen);
                Copy(new Rect(r.x,r.y+(compact?0:27),r.width,compact?r.height:39),TimeNames[i],center,Paper);
                if(selected) Fill(new Rect(r.center.x-8,r.yMax-5,16,1),Brass);
            }
        }

        void SelectTime(int i)
        {
            world.timeMode=i;
            if(!automation)PlayerPrefs.SetInt("Time",i);
        }

        void Preferences(Rect area)
        {
            float x=area.x+24,y=area.y+88,w=area.width-48;
            volume=Slider(new Rect(x,y,w,31),"Volume utama",volume,0,1);
            effects=Slider(new Rect(x,y+38,w,31),"Efek suara",effects,0,1);
            sensitivity=Slider(new Rect(x,y+76,w,31),"Sensitivitas kamera",sensitivity,.25f,2.5f);
            Copy(new Rect(x,y+124,180,21),"Kualitas grafis",caption,Linen);
            float segment=(w-16)/3;
            for(int i=0;i<QualityNames.Length;i++)
                if(Button(new Rect(x+i*(segment+8),y+149,segment,35),"quality."+i,QualityNames[i],quality==i?ToneStyle.Selected:ToneStyle.Quiet))
                    SetQuality(i);
            Copy(new Rect(x,y+198,140,22),"Waktu di desa",caption,Linen);
            TimeChoices(x,y+221,w,true);
            if(!automation)
            {
                PlayerPrefs.SetFloat("Master",volume);
                PlayerPrefs.SetFloat("Effects",effects);
                PlayerPrefs.SetFloat("Sensitivity",sensitivity);
                PlayerPrefs.SetInt("Quality",quality);
            }
        }

        float Slider(Rect row,string name,float value,float min,float max)
        {
            Copy(new Rect(row.x,row.y+7,212,24),name,bodyCopy,Paper);
            var track=new Rect(row.x+218,row.y+4,row.width-270,25);
            float f=Mathf.InverseLerp(min,max,value),cy=track.center.y;
            Fill(new Rect(track.x,cy-1,track.width,2),Rule);
            Fill(new Rect(track.x,cy-1,track.width*f,2),Brass);
            Dot(new Vector2(track.x+track.width*f,cy),9,Paper);
            Copy(new Rect(track.xMax+12,row.y+7,46,21),
                name=="Sensitivitas kamera"?value.ToString("0.0"):Mathf.RoundToInt(f*100)+"%",detail,Linen);
            if(!mobile) return GUI.HorizontalSlider(track,value,min,max,GUIStyle.none,sliderThumb);
            if(Touchscreen.current==null) return value;
            foreach(var touch in Touchscreen.current.touches)
            {
                if(!touch.press.isPressed)continue;
                Vector2 local(Vector2 p)=>new((p.x-safe.xMin)/uiScale,(safe.yMax-p.y)/uiScale);
                if(track.Contains(local(touch.startPosition.ReadValue())))
                    return Mathf.Lerp(min,max,(local(touch.position.ReadValue()).x-track.x)/track.width);
            }
            return value;
        }

        void Guide(Rect area)
        {
            float x=area.x+24,y=area.y+88;
            float split=x+312;
            Copy(new Rect(x,y,250,30),"Windows",cardFace,Paper);
            Copy(new Rect(split,y,250,30),"Android",cardFace,Paper);
            GuideRow(x,y+36,"WASD","Bergerak. Shift untuk berlari.");
            GuideRow(x,y+70,"Mouse","Arahkan pandangan.");
            GuideRow(x,y+104,"T","Bidik, lalu klik kiri untuk pindah.");
            GuideRow(x,y+138,"E","Berinteraksi dengan objek.");
            GuideRow(x,y+172,"Tab","Buka kursor untuk memilih panel.");
            Copy(new Rect(split,y+36,278,180),
                "Gerakkan joystick kiri untuk berjalan dan geser sisi kanan untuk melihat.\n\nPilih Bidik, arahkan ke tujuan yang aman, lalu ketuk Pindah.\n\nKetuk Interaksi saat petunjuk objek muncul.",bodyCopy,Linen);
        }

        void GuideRow(float x,float y,string key,string description)
        {
            KeyCap(new Rect(x,y,61,24),key);
            Copy(new Rect(x+74,y+3,229,22),description,detail,Linen);
        }

        void About(Rect area)
        {
            float x=area.x+25,y=area.y+88;
            Copy(new Rect(x,y,420,44),"Yūgen Mura",locationFace,Paper);
            Copy(new Rect(x,y+39,450,42),"Japanese Village · A Virtual Reality Experience",bodyCopy,Linen);
            Copy(new Rect(x,y+86,443,26),"Realitas Virtual dan Augmentasi",caption,Brass);
            Copy(new Rect(x,y+113,443,53),"Lathiva Safina Almasea",bodyCopy,Paper);
        }

        void Pause(Rect area)
        {
            float x=area.x+24,y=area.y+88,w=area.width-48,gap=10,c=(w-gap)*.5f;
            if(Button(new Rect(x,y,c,44),"pause.destinations","Destinasi",icon:Mark.Place))Open("destinations");
            if(Button(new Rect(x+c+gap,y,c,44),"pause.settings","Pengaturan"))Open("settings");
            if(Button(new Rect(x,y+54,c,44),"pause.guide","Panduan"))Open("guide");
            if(Button(new Rect(x+c+gap,y+54,c,44),"pause.photo","Photo Mode")){Show("");photo=true;UpdateCursor();}
            if(Button(new Rect(x,y+108,w,42),"pause.home","Kembali ke Menu Utama"))ReturnToMain();
        }

        int CurrentLight()
        {
            int chosen=0;
            float best=360;
            for(int i=0;i<VillageWorld.Hours.Length;i++)
            {
                float distance=Mathf.Abs(Mathf.DeltaAngle(world.hour*360,VillageWorld.Hours[i]*360));
                if(distance>=best)continue;
                chosen=i;best=distance;
            }
            return chosen+1;
        }

        bool ToolbarAction(Rect rect,string id,string label,Mark mark)
        {
            bool clicked=Target(rect,id,toolbar:true);
            float textWidth=navFace.CalcSize(new GUIContent(label)).x;
            float start=rect.center.x-(textWidth+21)*.5f;
            Icon(mark,start,rect.center.y-6.5f,13,Brass);
            Copy(new Rect(start+21,rect.y,textWidth+2,rect.height),label,navFace,Paper);
            return clicked;
        }

        void Hud()
        {
            int light=CurrentLight();
            string currentPlace=VillageWorld.Places[activeSite];
            float labelWidth=Mathf.Max(148,locationFace.CalcSize(new GUIContent(currentPlace)).x+48);
            Color glass=new(.136f,.118f,.101f,.77f);
            Color rim=new(.88f,.73f,.52f,.32f);
            const float margin=24,y=20,h=45;
            var badge=new Rect(margin,y,labelWidth,h);
            Card(badge,glass,rim,true);
            Icon(Mark.Place,badge.x+13,badge.y+9,13,Brass);
            Copy(new Rect(badge.x+34,badge.y-1,badge.width-42,31),currentPlace,locationFace,Paper);
            Icon(TimeMarks[light],badge.x+35,badge.y+28,9,Brass);
            Copy(new Rect(badge.x+49,badge.y+24,90,19),TimeNames[light],detail,Linen);

            var toolbar=new Rect(width-margin-261,y,261,h);
            Card(toolbar,glass,rim,true);
            Fill(new Rect(toolbar.x+98,y+12,1,21),rim);
            Fill(new Rect(toolbar.x+181,y+12,1,21),rim);
            if(ToolbarAction(new Rect(toolbar.x+3,y+3,93,h-6),"hud.destinations","Destinasi",Mark.Place))Open("destinations");
            if(ToolbarAction(new Rect(toolbar.x+100,y+3,79,h-6),"hud.time","Waktu",Mark.Time))Open("time");
            if(ToolbarAction(new Rect(toolbar.x+183,y+3,75,h-6),"hud.pause","Jeda",Mark.Pause))Show("pause");
            Dot(new Vector2(width*.5f,height*.5f),4.2f,Paper);
            if(aiming || nearby) Prompt();
            if(!mobile)return;
            ColorImage(new Rect(24,height-114,91,91),joystick,new Color(.88f,.79f,.66f,.74f));
            ColorImage(new Rect(53+stick.x*25,height-85-stick.y*25,33,33),knob,new Color(.95f,.83f,.68f,.62f));
            if(Button(new Rect(width-150,height-70,127,47),"hud.aim",aiming?"Pindah":"Bidik",aiming&&valid?ToneStyle.Selected:ToneStyle.Quiet))ConfirmRay();
            if(Button(new Rect(width-150,height-124,127,47),"hud.interact",aiming?"Batal":"Interaksi"))
            {
                if(aiming)CancelAim();
                else if(!moving && nearby)nearby.Use(this);
            }
        }

        void Prompt()
        {
            if(noticeUntil>Time.unscaledTime)return;
            string action=aiming?(valid?(targetAnchor>=0?VillageWorld.Places[targetAnchor]:"Tujuan aman"):"Tujuan tidak aman")
                :nearby.Label;
            string hint=aiming?(valid?(mobile?"Pindah":"Klik kiri"):""):(mobile?"Ketuk":"E");
            float y=height*.73f;
            if (measuredPrompt != action)
            {
                measuredPrompt = action;
                measuredPromptWidth = actionFace.CalcSize(new GUIContent(action)).x;
            }
            float w=Mathf.Clamp(measuredPromptWidth+(hint.Length==0?53:104),153,320);
            var r=new Rect((width-w)*.5f,y,w,43);
            Card(r,new Color(.11f,.099f,.089f,.93f),Rule,true);
            float left=r.x+12;
            if(hint.Length!=0)
            {
                float keyWidth=hint.Length==1?26:60;
                KeyCap(new Rect(left,y+9,keyWidth,25),hint);
                left+=keyWidth+12;
            }
            else
            {
                Dot(new Vector2(left+6,r.center.y),6,aiming?Petal:Brass);
                left+=22;
            }
            Copy(new Rect(left,y,r.xMax-left-9,r.height),action,actionFace,aiming?(valid?Leaf:Petal):Paper);
        }

        void Information()
        {
            var pair=notice.Split(new[]{" / "},2,StringSplitOptions.None);
            float w=pair.Length==2?390:340;
            var r=new Rect((width-w)*.5f,height*.72f,w,pair.Length==2?72:39);
            Card(r,new Color(.13f,.112f,.095f,.96f),Rule,true);
            Fill(new Rect(r.x+11,r.y+12,2,r.height-24),Brass);
            if(pair.Length==2)
            {
                Copy(new Rect(r.x+22,r.y+7,w-42,34),pair[0].Trim(),cardFace,Paper);
                Copy(new Rect(r.x+23,r.y+42,w-42,25),pair[1].Trim(),detail,Linen);
            }
            else Copy(new Rect(r.x+22,r.y,w-42,r.height),notice,actionFace,Paper);
        }

        void OnApplicationPause(bool paused) { if(paused&&!automation) PlayerPrefs.Save(); }
        void OnApplicationQuit() { if(!automation) PlayerPrefs.Save(); }
    }
}
