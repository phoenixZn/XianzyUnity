using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using YooAsset.Editor;


/// <summary>保留工程构建配置和窗口，仅在启用热更新时连接可选的构建工具。</summary>
public class AppBuilderWindow : EditorWindow
{
    private AppBuildSettings _appBuildSettings;

    private Toolbar _toolbar;
    private ToolbarMenu _packageMenu;
    private ToolbarMenu _appBuildSettingMenu;
    private ToolbarMenu _appRuntimeSettingMenu;
    private VisualElement _container;

    [MenuItem("XTools/App Builder", false, 102)]
    public static void OpenWindow()
    {
        AppBuilderWindow window =
            GetWindow<AppBuilderWindow>("App Builder", true, WindowsDefine.DockedWindowTypes);
        window.minSize = new Vector2(800, 600);
    }

    /// <summary>重载后重新判断代码模式，防止旧窗口继续使用已卸载的构建步骤。</summary>
    public void CreateGUI()
    {
        try
        {
            VisualElement root = this.rootVisualElement;
            root.Clear();
            if (!AppConfig.HybridClrEnabled)
            {
                // 普通模式尚未接入此构建窗口，避免将混合用途的 Raw 包当作普通 AB 处理。
                root.Add(new HelpBox("当前为普通模式，可直接在编辑器中运行。此窗口仅支持热更新构建，" +
                    "如需使用，请选择 XTools/代码运行模式/启用 HybridCLR。", HelpBoxMessageType.Info));
                return;
            }

            // 加载布局文件
            var visualAsset = UxmlLoader.LoadWindowUXML<AppBuilderWindow>();
            if (visualAsset == null)
                return;

            visualAsset.CloneTree(root);
            _toolbar = root.Q<Toolbar>("Toolbar");
            _container = root.Q("Container");
            

            var appBuildSettings = FindAllAppBuildSettings();
            if (appBuildSettings.Count == 0)
            {
                var label = new Label();
                label.text = "Not found any AppBuildSettings";
                label.style.width = 100;
                _toolbar.Add(label);
                return;
            }

            // App Builder 打包设置
            {
                _appBuildSettings = appBuildSettings[0];
                _appBuildSettingMenu = new ToolbarMenu();
                _appBuildSettingMenu.style.width = 200;
                foreach (var appBuildSetting in appBuildSettings)
                {
                    _appBuildSettingMenu.menu.AppendAction(appBuildSetting.name,
                        AppBuildSettingMenuAction, AppBuildSettingMenuFun, appBuildSetting);
                }

                _toolbar.Add(_appBuildSettingMenu);
            }
            var appRuntimeSettings = FindAllAppRuntimeSettings();
            if (appRuntimeSettings.Count == 0)
            {
                var label = new Label();
                label.text = "Not found any AppRuntimeSettings";
                label.style.width = 100;
                _toolbar.Add(label);
                return;
            }
            
            _appBuildSettings.RuntimeSettings = appRuntimeSettings[0];
            _appRuntimeSettingMenu = new ToolbarMenu();
            _appRuntimeSettingMenu.style.width = 200;
            foreach (var runtimeSettings in appRuntimeSettings)
            {
                _appRuntimeSettingMenu.menu.AppendAction(runtimeSettings.name,
                    AppRuntimeSettingMenuAction, AppRuntimeSettingMenuFun, runtimeSettings);
            }

            _toolbar.Add(_appRuntimeSettingMenu);
            
            
            RefreshBuildPipelineView();
        }
        catch (Exception e)
        {
            Debug.LogError(e.ToString());
        }
    }

    private void RefreshBuildPipelineView()
    {
        // 清空扩展区域
        _container.Clear();
        
        _appBuildSettingMenu.text = _appBuildSettings.name;
        _appRuntimeSettingMenu.text = _appBuildSettings.RuntimeSettings.name;
        var buildTarget = EditorUserBuildSettings.activeBuildTarget;

        var buildTools = GetBuildTools();
        if (!buildTools.IsInstalled)
        {
            _container.Add(new HelpBox("热更构建待准备。请在构建前通过 HybridCLR/Installer... 安装匹配的工具链。" +
                "编辑器 Play 无需安装。", HelpBoxMessageType.Warning));
        }

        new AppScriptableBuildPipelineViewer(buildTarget, _appBuildSettings, _container, buildTools);
    }

    /// <summary>查找按需编译的 HybridCLR 构建工具，实现缺失或重复时拒绝继续操作。</summary>
    internal static IHybridBuildTools GetBuildTools()
    {
        Type implementation = null;
        foreach (var type in TypeCache.GetTypesDerivedFrom<IHybridBuildTools>())
        {
            if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters)
                continue;

            if (implementation != null)
                throw new InvalidOperationException($"检测到多个热更新构建工具，无法确定使用哪一个。{implementation.FullName}, {type.FullName}");

            implementation = type;
        }

        if (implementation == null)
            throw new InvalidOperationException("未找到热更新构建工具，请检查 HybridCLR 插件是否已安装且 Xease.HybridCLR.Editor 编译成功。");

        return (IHybridBuildTools)Activator.CreateInstance(implementation);
    }

    /// <summary>
    /// 查找工程下所有 AppBuildSettings 配置资产。
    /// </summary>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    List<AppBuildSettings> FindAllAppBuildSettings()
    {
        var appBuildSettings = new List<AppBuildSettings>();
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(AppBuildSettings)}");
        if (guids.Length == 0)
            throw new System.Exception($"Not found any assets : {nameof(AppBuildSettings)}");

        foreach (string assetGUID in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(assetGUID);
            var assetType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            if (assetType == typeof(AppBuildSettings))
            {
                var appBuildSetting = AssetDatabase.LoadAssetAtPath<AppBuildSettings>(assetPath);
                if (appBuildSetting == null)
                {
                    throw new System.Exception($"LoadError : {assetPath}");
                }

                appBuildSettings.Add(appBuildSetting);
            }
        }

        return appBuildSettings;
    }
    
    /// <summary>
    /// 查找工程下所有 AppRuntimeSettings 配置资产。
    /// </summary>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    List<AppRuntimeSettings> FindAllAppRuntimeSettings()
    {
        var appRuntimeSettings = new List<AppRuntimeSettings>();
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(AppRuntimeSettings)}");
        if (guids.Length == 0)
            throw new System.Exception($"Not found any assets : {nameof(AppRuntimeSettings)}");

        foreach (string assetGUID in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(assetGUID);
            var assetType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            if (assetType == typeof(AppRuntimeSettings))
            {
                var appRuntimeSetting = AssetDatabase.LoadAssetAtPath<AppRuntimeSettings>(assetPath);
                if (appRuntimeSetting == null)
                {
                    throw new System.Exception($"LoadError : {assetPath}");
                }

                appRuntimeSettings.Add(appRuntimeSetting);
            }
        }

        return appRuntimeSettings;
    }
    
    void AppRuntimeSettingMenuAction(DropdownMenuAction action)
    {
        var targetSetting = (AppRuntimeSettings) action.userData;
        if (_appBuildSettings.RuntimeSettings != targetSetting)
        {
            _appBuildSettings.RuntimeSettings = targetSetting;
            RefreshBuildPipelineView();
        }
    }
    private DropdownMenuAction.Status AppRuntimeSettingMenuFun(DropdownMenuAction action)
    {
        var targetSetting = (AppRuntimeSettings) action.userData;
        if (_appBuildSettings.RuntimeSettings == targetSetting)
            return DropdownMenuAction.Status.Checked;
        else
            return DropdownMenuAction.Status.Normal;
    }
    
    
    void AppBuildSettingMenuAction(DropdownMenuAction action)
    {
        var targetSetting = (AppBuildSettings) action.userData;
        if (_appBuildSettings != targetSetting)
        {
            _appBuildSettings = targetSetting;
            RefreshBuildPipelineView();
        }
    }

    private DropdownMenuAction.Status AppBuildSettingMenuFun(DropdownMenuAction action)
    {
        var targetSetting = (AppBuildSettings) action.userData;
        if (_appBuildSettings == targetSetting)
            return DropdownMenuAction.Status.Checked;
        else
            return DropdownMenuAction.Status.Normal;
    }

    
}