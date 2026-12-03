using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class GoogleSheetSettings : ScriptableObject
{
    private const string MenuPath = "Tools/Google Sheet/Select Settings";
    private const string DefaultAssetPath = "Assets/Ignore/GoogleSheetSettings.asset";
    private const string CsvUrlFormat = "https://docs.google.com/spreadsheets/d/{0}/export?format=csv&gid={1}";

    [Serializable]
    private class SheetTab
    {
        [Tooltip("익스포터가 찾는 탭 이름 (예: Localization, LoadingBackground)")]
        public string _name;

        [Tooltip("탭 주소 끝의 gid= 뒤 숫자")]
        public string _gid;

        public bool HasName(string tabName)
        {
            return _name != null && string.Equals(_name.Trim(), tabName, StringComparison.OrdinalIgnoreCase);
        }

        public bool HasGid => !string.IsNullOrWhiteSpace(_gid);
    }

    [Header("Google Sheet")]
    [Tooltip("시트 주소의 /d/ 와 /edit 사이 값")]
    [SerializeField] private string _sheetId;

    [Tooltip("익스포트할 탭 목록. 테이블을 추가하면 여기에 한 줄 추가한다.")]
    [SerializeField] private List<SheetTab> _tabs = new List<SheetTab>();

    private bool HasSheetId => !string.IsNullOrWhiteSpace(_sheetId);

    [MenuItem(MenuPath)]
    public static void Select()
    {
        if (!TryFind(nameof(GoogleSheetSettings), out GoogleSheetSettings settings))
        {
            return;
        }

        if (settings == null && !TryCreate(out settings))
        {
            return;
        }

        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
    }

    public static bool TryGetCsvUrl(string tabName, string owner, out string url)
    {
        url = null;

        if (!TryFind(owner, out GoogleSheetSettings settings))
        {
            return false;
        }

        if (settings == null || !settings.HasSheetId)
        {
            Debug.LogError($"{owner}: set the sheet ID first. Use {MenuPath}.");
            Select();
            return false;
        }

        if (!settings.TryGetGid(tabName, out string gid))
        {
            Debug.LogError($"{owner}: add a '{tabName}' tab and its gid. Use {MenuPath}.");
            Select();
            return false;
        }

        url = string.Format(CsvUrlFormat, settings._sheetId.Trim(), gid);
        return true;
    }

    private static bool TryFind(string owner, out GoogleSheetSettings settings)
    {
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(GoogleSheetSettings)}");
        settings = null;

        if (guids.Length > 1)
        {
            string[] paths = Array.ConvertAll(guids, AssetDatabase.GUIDToAssetPath);
            Debug.LogError($"{owner}: found {guids.Length} {nameof(GoogleSheetSettings)} assets. Keep only one.\n{string.Join("\n", paths)}");
            return false;
        }

        if (guids.Length == 1)
        {
            settings = AssetDatabase.LoadAssetAtPath<GoogleSheetSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        return true;
    }

    private static bool TryCreate(out GoogleSheetSettings settings)
    {
        settings = null;

        if (File.Exists(DefaultAssetPath))
        {
            Debug.LogError($"{nameof(GoogleSheetSettings)}: '{DefaultAssetPath}' exists but could not be loaded. Fix or delete it.");
            return false;
        }

        settings = CreateInstance<GoogleSheetSettings>();

        Directory.CreateDirectory(Path.GetDirectoryName(DefaultAssetPath));
        AssetDatabase.CreateAsset(settings, DefaultAssetPath);
        AssetDatabase.SaveAssets();

        return true;
    }

    private bool TryGetGid(string tabName, out string gid)
    {
        gid = null;

        if (_tabs == null)
        {
            return false;
        }

        foreach (SheetTab sheetTab in _tabs)
        {
            if (sheetTab == null || !sheetTab.HasName(tabName))
            {
                continue;
            }

            if (!sheetTab.HasGid)
            {
                return false;
            }

            gid = sheetTab._gid.Trim();
            return true;
        }

        return false;
    }
}
