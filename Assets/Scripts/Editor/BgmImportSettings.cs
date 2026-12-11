using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>
    /// Resources/Audio/BGM 안의 배경음악을 넣을 때 휴대폰에 맞는 설정으로 바꿔 줘요.
    /// 통째로 메모리에 풀지 않고 조금씩 읽어서(Streaming) 메모리를 아끼고, 백그라운드에서 미리 불러와요.
    /// </summary>
    public class BgmImportSettings : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Audio/BGM/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
        }
    }
}
