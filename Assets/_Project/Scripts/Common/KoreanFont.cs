using UnityEngine;

namespace DongHwa.Common
{
    // 한글 글꼴 공급기.
    // Unity 기본 글꼴(LegacyRuntime)에는 한글이 없어서, 대사·석판·체스판 정보처럼 한글을 쓰는 Text는
    // 실행 중에 이 글꼴로 바꿔 끼운다. 한 번 만든 글꼴은 static 변수에 담아 모든 씬이 같이 쓴다.
    // shortcut: OS의 한글 글꼴을 빌려 쓴다(Windows 맑은 고딕), 게임 전용 한글 픽셀 글꼴이 정해지면 폰트 에셋으로 교체.
    public static class KoreanFont
    {
        static Font font,display;

        // Opening an intervening scene can unload a dynamic atlas while its Font still exists.
        static bool Ready(Font face) => face && face.material && face.material.mainTexture;

        // Keep Korean body copy and the serif display face in separate dynamic atlases.
        public static Font Display
        {
            get
            {
                if(!Ready(display))
                    display=Font.CreateDynamicFontFromOSFont(new[]{"Batang","바탕","AppleMyungjo","Noto Serif CJK KR","Malgun Gothic"},42);
                return Ready(display) ? display : Get(32);
            }
        }

        // 한글 글꼴을 돌려준다. 처음 부를 때만 OS에서 찾아 만들고, 이후에는 만든 것을 그대로 돌려준다.
        // 이름 목록은 앞에서부터 찾는다: Windows → macOS → Linux 순.
        // size는 동적 글꼴의 기본 크기일 뿐이고, 실제 글자 크기는 각 Text의 fontSize를 따른다.
        public static Font Get(int size) =>
            Ready(font) ? font : font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, size);
    }
}
