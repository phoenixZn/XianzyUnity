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
public class HybridBuilderWindow : EditorWindow
{
    private HybridBuilderSettings _hybridBuilderSettings;

    private Toolbar _toolbar;
    private ToolbarMenu _packageMenu;
    private ToolbarMenu _hybridBuilderSettingMenu;
    private ToolbarMenu _hybridRuntimeSettingMenu;
    private VisualElement _container;

    [MenuItem("HybridTool/Hybrid Builder", false, 102)]
    public static void OpenWindow()
    {
        HybridBuilderWindow window =
            GetWindow<HybridBuilderWindow>("Hybrid Builder", true, WindowsDefine.DockedWindowTypes);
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
            var visualAsset = UxmlLoader.LoadWindowUXML<HybridBuilderWindow>();
            if (visualAsset == null)
                return;

            visualAsset.CloneTree(root);
            _toolbar = root.Q<Toolbar>("Toolbar");
            _container = root.Q("Container");
            

            var hybridBuilderSettings = FindAllHybridBuilderSettings();
            if (hybridBuilderSettings.Count == 0)
            {
                var label = new Label();
                label.text = "Not found any HybridBuilderSetting";
                label.style.width = 100;
                _toolbar.Add(label);
                return;
            }

            //HybridBuilder打包设置
            {
                _hybridBuilderSettings = hybridBuilderSettings[0];
                _hybridBuilderSettingMenu = new ToolbarMenu();
                _hybridBuilderSettingMenu.style.width = 200;
                foreach (var hybridBuilderSetting in hybridBuilderSettings)
                {
                    _hybridBuilderSettingMenu.menu.AppendAction(hybridBuilderSetting.name,
                        HybridBuilderSettingMenuAction, HybridBuilderSettingMenuFun, hybridBuilderSetting);
                }

                _toolbar.Add(_hybridBuilderSettingMenu);
            }
            var hybridRuntimeSettings = FindAllHybridRuntimeSettings();
            if (hybridRuntimeSettings.Count == 0)
            {
                var label = new Label();
                label.text = "Not found any hybridRuntimeSetting";
                label.style.width = 100;
                _toolbar.Add(label);
                return;
            }
            
            _hybridBuilderSettings.RuntimeSettings = hybridRuntimeSettings[0];
            _hybridRuntimeSettingMenu = new ToolbarMenu();
            _hybridRuntimeSettingMenu.style.width = 200;
            foreach (var runtimeSettings in hybridRuntimeSettings)
            {
                _hybridRuntimeSettingMenu.menu.AppendAction(runtimeSettings.name,
                    HybridBuilderRuntimeMenuAction, HybridRuntimeSettingMenuFun, runtimeSettings);
            }

            _toolbar.Add(_hybridRuntimeSettingMenu);
            
            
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
        
        _hybridBuilderSettingMenu.text = _hybridBuilderSettings.name;
        _hybridRuntimeSettingMenu.text = _hybridBuilderSettings.RuntimeSettings.name;
        var buildTarget = EditorUserBuildSettings.activeBuildTarget;

        var buildTools = GetBuildTools();
        if (!buildTools.IsInstalled)
        {
            _container.Add(new HelpBox("热更构建待准备。请在构建前通过 HybridCLR/Installer... 安装匹配的工具链。" +
                "编辑器 Play 无需安装。", HelpBoxMessageType.Warning));
        }

        new HybridScriptableBuildPipelineViewer(buildTarget, _hybridBuilderSettings, _container, buildTools);
    }

    /// <summary>查找可选包提供的唯一构建工具，包缺失或重复时拒绝继续操作。</summary>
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
            throw new InvalidOperationException("未找到热更新构建工具，请检查 HybridCLR 适配包是否已安装并完成编译。");

        return (IHybridBuildTools)Activator.CreateInstance(implementation);
    }

    /// <summary>
    /// 查找工程下所有HybridBuilderSetting类型文件
    /// </summary>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    List<HybridBuilderSettings> FindAllHybridBuilderSettings()
    {
        var hybridBuilderSettings = new List<HybridBuilderSettings>();
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(HybridBuilderSettings)}");
        if (guids.Length == 0)
            throw new System.Exception($"Not found any assets : {nameof(HybridBuilderSettings)}");

        foreach (string assetGUID in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(assetGUID);
            var assetType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            if (assetType == typeof(HybridBuilderSettings))
            {
                var hybridBuilderSetting = AssetDatabase.LoadAssetAtPath<HybridBuilderSettings>(assetPath);
                if (hybridBuilderSetting == null)
                {
                    throw new System.Exception($"LoadError : {assetPath}");
                }

                hybridBuilderSettings.Add(hybridBuilderSetting);
            }
        }

        return hybridBuilderSettings;
    }
    
    /// <summary>
    /// 查找工程下所有HybridBuilderSetting类型文件
    /// </summary>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    List<HybridRuntimeSettings> FindAllHybridRuntimeSettings()
    {
        var hybridRuntimeSettings = new List<HybridRuntimeSettings>();
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(HybridRuntimeSettings)}");
        if (guids.Length == 0)
            throw new System.Exception($"Not found any assets : {nameof(HybridRuntimeSettings)}");

        foreach (string assetGUID in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(assetGUID);
            var assetType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            if (assetType == typeof(HybridRuntimeSettings))
            {
                var hybridRuntimeSetting = AssetDatabase.LoadAssetAtPath<HybridRuntimeSettings>(assetPath);
                if (hybridRuntimeSetting == null)
                {
                    throw new System.Exception($"LoadError : {assetPath}");
                }

                hybridRuntimeSettings.Add(hybridRuntimeSetting);
            }
        }

        return hybridRuntimeSettings;
    }
    
    void HybridBuilderRuntimeMenuAction(DropdownMenuAction action)
    {
        var targetSetting = (HybridRuntimeSettings) action.userData;
        if (_hybridBuilderSettings.RuntimeSettings != targetSetting)
        {
            _hybridBuilderSettings.RuntimeSettings = targetSetting;
            RefreshBuildPipelineView();
        }
    }
    private DropdownMenuAction.Status HybridRuntimeSettingMenuFun(DropdownMenuAction action)
    {
        var targetSetting = (HybridRuntimeSettings) action.userData;
        if (_hybridBuilderSettings.RuntimeSettings == targetSetting)
            return DropdownMenuAction.Status.Checked;
        else
            return DropdownMenuAction.Status.Normal;
    }
    
    
    void HybridBuilderSettingMenuAction(DropdownMenuAction action)
    {
        var targetSetting = (HybridBuilderSettings) action.userData;
        if (_hybridBuilderSettings != targetSetting)
        {
            _hybridBuilderSettings = targetSetting;
            RefreshBuildPipelineView();
        }
    }

    private DropdownMenuAction.Status HybridBuilderSettingMenuFun(DropdownMenuAction action)
    {
        var targetSetting = (HybridBuilderSettings) action.userData;
        if (_hybridBuilderSettings == targetSetting)
            return DropdownMenuAction.Status.Checked;
        else
            return DropdownMenuAction.Status.Normal;
    }

    
}