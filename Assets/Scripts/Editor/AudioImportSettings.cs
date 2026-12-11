using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>
    /// Resources/Audio 안의 소리를 넣을 때 휴대폰에 맞는 설정으로 바꿔 줘요.
    ///   배경음악(BGM): 통째로 메모리에 풀지 않고 조금씩 읽어서(Streaming) 메모리를 아껴요.
    ///   효과음(SFX):   짧으니 미리 풀어 두고(Decompress On Load) 바로바로 나게 해요. 모노로 충분해요.
    /// </summary>
    public class AudioImportSettings : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            bool bgm = path.Contains("/Resources/Audio/BGM/");
            bool sfx = path.Contains("/Resources/Audio/SFX/");
            if (!bgm && !sfx) return;

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = sfx;
            importer.loadInBackground = bgm;
            var settings = importer.defaultSampleSettings;
            settings.loadType = bgm ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = bgm ? 0.6f : 0.7f;
            importer.defaultSampleSettings = settings;
        }
    }
}
