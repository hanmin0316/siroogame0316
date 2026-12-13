using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>
    /// Resources/Fx/PixelFx 의 픽셀 이펙트 시트를 넣을 때 픽셀아트에 맞게 바꿔 줘요.
    ///   크기를 2의 거듭제곱으로 늘리지 않아요 (칸 위치가 어긋나지 않게).
    ///   점 필터(Point): 확대해도 픽셀이 뭉개지지 않아요. 밉맵 없음.
    ///   압축은 고화질(CompressedHQ): 휴대폰 메모리를 아끼면서 색이 덜 깨지게.
    /// </summary>
    public class PixelFxImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Fx/PixelFx/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
