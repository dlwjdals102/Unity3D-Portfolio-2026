using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;

// 서바이벌 화면에 쓰는 글자만 담은 정적 글꼴을 만든다 (experiments/14).
// 동적 글꼴은 처음 나오는 글자를 실행 중에 그려 넣고, 에디터에서는 그때마다 에셋 파일이 바뀌어 저장소에 계속 변경으로 나타났다.
// 화면에 쓰는 글자는 코드와 씬에 모두 정해져 있으므로 미리 담아 둔다. 화면 문구를 바꾸면 이 메뉴를 다시 누른다.
// 빠진 글자가 있으면 화면에 네모로 나오고 TextMeshPro가 콘솔에 경고한다.
// 같은 에셋을 다시 채우므로 씬의 글꼴 연결이 유지된다.
public static class SurvivalFontBuilder
{
    private const string FontAssetPath = "Assets/Fonts/NotoSansKR/NotoSansKR-Regular SDF.asset";
    private const string ScriptFolder = "Assets/Scripts/Survival";
    private const string ScenePath = "Assets/Scenes/Survival.unity";

    [MenuItem("Tools/UI/Build Survival Font")]
    public static void Build()
    {
        string characters = CollectCharacters();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        // 정적 글꼴에는 글자를 더할 수 없어, 담는 동안만 동적으로 바꾼다.
        font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        font.ClearFontAssetData();
        font.TryAddCharacters(characters, out string missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;

        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssetIfDirty(font); // 다른 에셋과 프로젝트 설정은 저장하지 않는다

        Debug.Log($"[SurvivalFontBuilder] 글자 {characters.Length}개, 글꼴에 담긴 글자 {font.characterTable.Count}개, " +
                  $"글자 그림 {font.atlasTextures.Length}장 ({font.atlasWidth} × {font.atlasHeight})");
        if (!string.IsNullOrEmpty(missing)) Debug.LogWarning($"[SurvivalFontBuilder] 담지 못한 글자: {missing}");
    }

    // 영문, 숫자, 기호(ASCII 전부)와, 코드의 문자열과 씬에 있는 그 밖의 글자.
    private static string CollectCharacters()
    {
        var found = new SortedSet<char>();
        for (char c = ' '; c <= '~'; c++) found.Add(c);

        foreach (string path in Directory.GetFiles(ScriptFolder, "*.cs"))
        {
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.Contains("[Tooltip(") || line.Contains("[Header(")) continue; // 에디터에만 보이는 글
                int comment = line.IndexOf("//");
                string code = comment >= 0 ? line.Substring(0, comment) : line;
                foreach (Match literal in Regex.Matches(code, "\"[^\"]*\""))
                    AddNonAscii(found, literal.Value);
            }
        }

        // 씬 파일은 한글을 테처럼 코드로 적는다. 화면 글자와 스킬 이름이 여기 들어 있다.
        foreach (Match escaped in Regex.Matches(File.ReadAllText(ScenePath), @"\\u([0-9A-Fa-f]{4})"))
            AddNonAscii(found, ((char)System.Convert.ToInt32(escaped.Groups[1].Value, 16)).ToString());

        return string.Concat(found);
    }

    private static void AddNonAscii(SortedSet<char> found, string text)
    {
        foreach (char c in text)
            if (c > '~') found.Add(c);
    }
}
