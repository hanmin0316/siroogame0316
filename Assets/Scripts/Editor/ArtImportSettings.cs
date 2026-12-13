using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>
    /// Resources/Art 의 그림(배경·영웅·의상·몬스터·아이콘)을 넣을 때 휴대폰에 맞게 바꿔 줘요.
    ///   압축: 폰에서는 ASTC (RGBA 그대로 두면 256x512 한 장이 512KB, ASTC 4x4 면 128KB).
    ///         캐릭터·아이콘은 테두리가 깨지지 않게 4x4(고화질), 큰 배경은 6x6.
    ///   밉맵: 2D 화면이라 캐릭터·아이콘은 거의 원래 크기로 보여서 꺼요 (메모리 33% 절약).
    ///         배경은 2048 그림을 화면에 줄여 보여 주니 밉맵을 켜서 반짝임(지글거림)을 막아요.
    ///   isReadable 끔: 코드가 픽셀을 읽지 않으니 메모리에 사본을 두지 않아요.
    /// 규칙을 바꾸면 Version 숫자를 올려 주세요. 유니티가 그림을 알아서 다시 가져와요.
    /// </summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        const uint Version = 1;
        const string ArtRoot = "Assets/Resources/Art";

        public override uint GetVersion() => Version;

        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(ArtRoot + "/")) return;

            bool background = path.Contains("/Art/Background/");
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = background;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = !background;
            importer.isReadable = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var format = background ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            foreach (var platform in new[] { "Android", "iPhone" })
            {
                var s = importer.GetPlatformTextureSettings(platform);
                s.overridden = true;
                s.maxTextureSize = 2048;
                s.format = format;
                s.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SetPlatformTextureSettings(s);
            }
        }

        /// <summary>이미 가져온 그림에도 위 규칙을 다시 적용해요 (몇 분 걸릴 수 있어요).</summary>
        [MenuItem("IdleGacha/폰 빌드/그림 압축 설정 다시 적용", priority = 220)]
        public static void ReimportAll()
        {
            AssetDatabase.ImportAsset(ArtRoot, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
