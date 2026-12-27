using UnityEditor;
using UnityEngine;

namespace DongHwa.EditorTools
{
    // Assets/_Project/Art 아래에 새 이미지를 넣으면 자동으로 픽셀 아트 임포트 설정을 넣어 준다.
    // 설정: 스프라이트 한 장, 32px = 월드 1단위, 점 필터(흐림 없음), 압축 없음, 밉맵 없음.
    // 처음 임포트할 때(.meta가 없을 때)만 적용하므로, 그 뒤 인스펙터에서 바꾼 값(피벗 등)은 유지된다.
    class PixelArtImporter : AssetPostprocessor
    {
        public const int PPU = 32; // Pixels Per Unit: 월드 1단위에 들어가는 픽셀 수. 카메라(Pixel Perfect Camera)도 32

        // Unity가 텍스처를 임포트하기 직전에 부른다.
        void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing || !assetPath.StartsWith("Assets/_Project/Art/") || assetPath.Contains("/Resources/")) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single; // 한 파일 = 스프라이트 하나(여러 장으로 잘리면 프레임마다 크기가 달라진다)
            ti.spritePixelsPerUnit = PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
        }
    }
}
