using UnityEditor;
using UnityEngine;

namespace DongHwa.EditorTools
{
    // Assets/_Project/Art 아래 이미지는 처음 임포트될 때 픽셀 아트 기본값을 받는다.
    // 처음 임포트할 때만 적용하므로 인스펙터에서 바꾼 값은 유지된다.
    class PixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing || !assetPath.StartsWith("Assets/_Project/Art/")) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = ProjectSetup.PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
        }
    }
}
