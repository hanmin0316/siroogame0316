using IdleGacha.Core;
using IdleGacha.Data;
using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>에디터 상단 메뉴 "IdleGacha" 에 개발용 기능을 추가합니다.</summary>
    public static class DefaultAssetCreator
    {
        const string Root = "Assets/Resources";
        const string DataFolder = "Assets/Resources/Data";

        [MenuItem("IdleGacha/기본 데이터 에셋 만들기")]
        static void CreateDefaultAssets()
        {
            string configPath = Root + "/" + GameConfig.ResourcePath + ".asset";
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(configPath) != null &&
                !EditorUtility.DisplayDialog("기본 데이터", "이미 GameConfig 에셋이 있어요. 기본값으로 덮어쓸까요?", "덮어쓰기", "취소"))
            {
                return;
            }

            EnsureFolder("Assets", "Resources");
            EnsureFolder(Root, "Data");

            var config = DefaultData.Create();
            foreach (var hero in config.party) Write(hero);
            foreach (var monster in config.monsters) Write(monster);
            Write(config.boss);
            Write(config.stageTable);
            Write(config.weapon);

            AssetDatabase.DeleteAsset(configPath);
            AssetDatabase.CreateAsset(config, configPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
            Debug.Log("기본 데이터 에셋을 만들었어요: " + configPath);
        }

        [MenuItem("IdleGacha/저장 데이터 초기화")]
        static void ResetSave()
        {
            if (Application.isPlaying && GameManager.Instance != null)
            {
                GameManager.Instance.ResetProgress();
            }
            else
            {
                SaveSystem.Delete();
            }
            Debug.Log("저장 데이터를 초기화했어요.");
        }

        static void Write(ScriptableObject asset)
        {
            string path = DataFolder + "/" + asset.name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
