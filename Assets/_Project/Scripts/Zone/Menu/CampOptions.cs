using System;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // Options live outside the demo save. Editor and automated tests use session state only.
    [Serializable]
    internal sealed class CampPrefs
    {
        public int volume=10;
        public int shake=2,look=2,cursor=1,fps=3,display;
        public bool damage=true,flash=true,assist=true;
        public string[] paths=new string[9];
    }

    internal sealed class CampOptions
    {
        const string PrefsKey="HuntingCamp.Controls.1";
        // Ten eligible keys for at most nine overrides. Preserve old settings
        // even when a player already uses Q for a combat action.
        static readonly Key[] swapKeys={
            Key.Q,Key.E,Key.G,
            Key.T,Key.Z,Key.X,
            Key.C,Key.V,Key.B,
            Key.N
        };
        public Key SwapKey {get;private set;}
        public string SwapHint {get;private set;}
        public bool SwapPressed => Keyboard.current?[SwapKey].wasPressedThisFrame==true;
        void FindSwapKey()
        {
            foreach(var key in swapKeys)
            {
                string path="<Keyboard>/"+key;
                bool inUse=false;
                for(int i=0;i<actions.Length;i++)
                    if(string.Equals(path,actions[i].bindings[bindings[i]].effectivePath,StringComparison.OrdinalIgnoreCase))
                    {inUse=true;break;}
                if(inUse) continue;
                SwapKey=key;
                SwapHint="["+key+"]   기술 교체";
                return;
            }
        }
        static CampPrefs session;
        readonly CampPrefs prefs;
        CampField field;
        public void BindField(CampField value) {field=value;Sync();}
        readonly InputAction[] actions=new InputAction[9];
        readonly int[] bindings=new int[9];
        static readonly int[] Caps={0,60,90,120,144,165};
        static readonly string[] Formats={"시스템 설정","1280 × 720 창","1600 × 900 창","1920 × 1080 창","전체 화면"};
        static readonly string[] Names={"공격","회피 / 패링","기술","구르기","형태 전환","이동 ↑","이동 ↓","이동 ←","이동 →"};
        static readonly string[] Pad={"X","B","Y","A","←"};
        static readonly string[] Settings={"화면 흔들림","조준 방향 시야","커서 크기","피해 숫자","피격 점멸","근접 조준 보정","프레임 제한","화면 모드","효과음 음량"};
        public static int SettingCount=>Settings.Length;
        public float Shake => prefs.shake*.36f;
        public float LookAhead => prefs.look*.5f;
        public float CursorScale => .75f+prefs.cursor*.25f;
        public bool Damage => prefs.damage;
        public int Count => Names.Length;
        public string MovementLabel => Label(5)+Label(7)+Label(6)+Label(8);
        public string HorizontalLabel => Label(7)+" "+Label(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() => session=null;

        public CampOptions(GameplayInput controls,CampField camp)
        {
            field=camp;
            if (session==null && !Application.isEditor && !Application.isBatchMode && PlayerPrefs.HasKey(PrefsKey))
            {
                try { session=JsonUtility.FromJson<CampPrefs>(PlayerPrefs.GetString(PrefsKey)); }
                catch(ArgumentException) { session=null; }
            }
            if(session?.paths?.Length!=9) session=new CampPrefs();
            prefs=session;
            prefs.fps=Mathf.Clamp(prefs.fps,0,Caps.Length-1);
            prefs.display=Mathf.Clamp(prefs.display,0,Formats.Length-1);
            for(int i=0;i<9;i++)
            {
                var a=actions[i]=controls[i switch {0=>"Attack",1=>"Guard",2=>"Skill",3=>"CampRoll",4=>"Slot1",_=>"Move"}];
                int n=bindings[i]=i<5 ? 0 : i-4;
                if(!string.IsNullOrEmpty(prefs.paths[i])) a.ApplyBindingOverride(n,prefs.paths[i]);
            }
            FindSwapKey();
            Sync();
            if(prefs.display!=0) Display();
        }

        public void Save()
        {
            if(Application.isEditor || Application.isBatchMode) return;
            try
            {
                PlayerPrefs.SetString(PrefsKey,JsonUtility.ToJson(prefs));
                PlayerPrefs.Save();
            }
            catch(PlayerPrefsException e)
            {
                // Let the menu finish closing and restore game time.
                Debug.LogWarning($"[DongHwa] 설정 저장 실패. 현재 실행 중에는 변경한 설정을 유지합니다. {e.Message}");
            }
        }

        void Sync()
        {
            if(field!=null){field.AimAssist=prefs.assist;field.Flashes=prefs.flash;}
            GameSound.Gain=Mathf.Clamp01(prefs.volume*.1f);
            if(Application.isEditor || Application.isBatchMode) return;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=prefs.fps==0 ? -1 : Caps[prefs.fps];
        }
        void Display()
        {
            if(Application.isEditor || Application.isBatchMode) return;
            int width=prefs.display switch {1=>1280,2=>1600,3=>1920,_=>Screen.currentResolution.width};
            int height=prefs.display is 0 or 4 ? Screen.currentResolution.height : width*9/16;
            var mode=prefs.display is 0 or 4 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if(Screen.width!=width || Screen.height!=height || Screen.fullScreenMode!=mode)
                Screen.SetResolution(width,height,mode);
        }
        public string Name(int i,bool keys) => keys ? Names[i] : Settings[i];
        public string Label(int i,bool pad=false)
        {
            if(pad && i<5) return Pad[i];
            string path=actions[i].bindings[bindings[i]].effectivePath;
            string key=path.Substring(path.LastIndexOf('/')+1);
            return key switch {
                "leftButton"=>"LMB","rightButton"=>"RMB","middleButton"=>"MMB","backButton"=>"M4","forwardButton"=>"M5",
                "space"=>"Space","leftShift"=>"LShift","rightShift"=>"RShift","leftCtrl"=>"LCtrl","rightCtrl"=>"RCtrl",
                _=>key.ToUpperInvariant()
            };
        }
        public string Value(int i) => i switch {
            0=>Mathf.RoundToInt(Shake*100)+"%", 1=>Mathf.RoundToInt(LookAhead*100)+"%",
            2=>Mathf.RoundToInt(CursorScale*100)+"%",3=>prefs.damage?"켬":"끔",4=>prefs.flash?"켬":"끔",
            5=>prefs.assist?"켬":"끔",6=>prefs.fps==0?"제한 없음":Caps[prefs.fps]+" FPS",7=>Formats[prefs.display],_=>prefs.volume*10+"%"
        };
        public void Change(int row,int d)
        {
            int Next(int n,int count) => (n+d+count)%count;
            switch(row)
            {
                case 0:prefs.shake=Next(prefs.shake,4);break;
                case 1:prefs.look=Next(prefs.look,4);break;
                case 2:prefs.cursor=Next(prefs.cursor,4);break;
                case 3:prefs.damage=!prefs.damage;break;
                case 4:prefs.flash=!prefs.flash;break;
                case 5:prefs.assist=!prefs.assist;break;
                case 6:prefs.fps=Next(prefs.fps,Caps.Length);break;
                case 7:prefs.display=Next(prefs.display,Formats.Length);Display();break;
                case 8:prefs.volume=Next(prefs.volume,11);break;
            }
            Sync();
        }

        public void ResetKeys()
        {
            for(int i=0;i<actions.Length;i++)
            {
                prefs.paths[i]=null;
                actions[i].RemoveBindingOverride(bindings[i]);
            }
            FindSwapKey();
        }

        public bool Bind(int row,string path)
        {
            if(string.IsNullOrEmpty(path) || row>=5 && path.StartsWith("<Mouse>")) return false;
            foreach(string reserved in new[]{"escape","enter","f5","m","tab","f","upArrow","downArrow","leftArrow","rightArrow"})
                if(path=="<Keyboard>/"+reserved) return false;
            for(int i=0;i<actions.Length;i++)
                if(i!=row && actions[i].bindings[bindings[i]].effectivePath==path) return false;
            prefs.paths[row]=path;
            actions[row].ApplyBindingOverride(bindings[row],path);
            FindSwapKey();
            return true;
        }
    }
}
