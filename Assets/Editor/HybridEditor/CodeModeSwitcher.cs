using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

/// <summary>成对切换 HybridCLR 及项目适配包。当前模式由 AOTPublic 重编译后的只读属性提供。</summary>
internal sealed class CodeModeSwitcher
{
    // 两个菜单共用切换流程，勾选状态取自已编译的模式。
    private const string BuiltInMenu = "XTools/代码运行模式/普通模式";
    private const string HybridMenu = "XTools/代码运行模式/启用 HybridCLR";

    // Git 版本与原工程锁文件一致。本地路径相对于 Packages/manifest.json。
    private const string PluginName = "com.code-philosophy.hybridclr";
    private const string PluginCommit = "59a3c3974a6e435e0ed57fb9af61fbbc6d17a8b7";
    private const string PluginUrl = "https://gitee.com/focus-creative-games/hybridclr_unity.git#" + PluginCommit;
    private const string AdapterName = "com.xease.hybridclr";
    private const string AdapterPath = "Integrations/HybridCLR";

    // UPM 更新可能先触发脚本域重载，只在本次编辑器会话内保留未完成的操作。
    private const string PendingKey = "Xease.CodeMode.Pending";
    private const string RestoreEnabledKey = "Xease.CodeMode.RestoreEnabled";
    // UPM 成功后允许编辑器安排编译的时间（秒），避免编译失败后菜单一直禁用。
    private const double ReloadTimeout = 90;

    // 一次菜单操作持有一个请求，脚本域重载后由 ResumeSwitch 接管校验。
    private AddAndRemoveRequest _request;
    // UPM 完成后才开始等待脚本重载，下载时间不计入。
    private double _reloadDeadline;

    [MenuItem(BuiltInMenu)]
    private static void UseBuiltIn() => new CodeModeSwitcher().Begin(false);

    [MenuItem(HybridMenu)]
    private static void UseHybrid() => new CodeModeSwitcher().Begin(true);

    [MenuItem(BuiltInMenu, true)]
    private static bool ValidateBuiltIn() => ValidateMenu(BuiltInMenu, !AppConfig.HybridClrEnabled);

    [MenuItem(HybridMenu, true)]
    private static bool ValidateHybrid() => ValidateMenu(HybridMenu, AppConfig.HybridClrEnabled);

    private static bool ValidateMenu(string menu, bool selected)
    {
        Menu.SetChecked(menu, selected);
        return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling
            && !EditorApplication.isUpdating && !BuildPipeline.isBuildingPlayer
            && string.IsNullOrEmpty(SessionState.GetString(PendingKey, ""));
    }

    private void Begin(bool enable)
    {
        try
        {
            var installed = PackageInfo.GetAllRegisteredPackages()
                .Where(p => p.name == AdapterName || p.name == PluginName)
                .Select(p => p.name).ToArray();
            if (enable && !File.Exists($"{AdapterPath}/package.json"))
                throw new FileNotFoundException($"缺少项目适配包，请恢复 {AdapterPath}/package.json。");

            // 再次点选当前模式可以复核配置，避免重复拉取插件。
            if (enable == AppConfig.HybridClrEnabled && installed.Length == (enable ? 2 : 0))
            {
                VerifyMode(enable);
                return;
            }

            SessionState.SetString(PendingKey, enable ? HybridMenu : BuiltInMenu);
            if (enable)
            {
                _request = Client.AddAndRemove(new[] { PluginUrl, $"file:../{AdapterPath}" }, null);
            }
            else
            {
                // 卸载后无法再调用插件 API，先关闭其构建回调。请求失败时恢复原值。
                if (AppConfig.HybridClrEnabled)
                {
                    var tools = HybridBuilderWindow.GetBuildTools();
                    SessionState.SetBool(RestoreEnabledKey, tools.Enabled);
                    tools.Enabled = false;
                }
                _request = Client.AddAndRemove(null, installed);
            }

            Debug.Log("正在切换代码运行模式，请等待 Unity 完成包解析和脚本重载。");
            EditorApplication.update += PollRequest;
        }
        catch (Exception ex)
        {
            Finish(ex.Message);
        }
    }

    private void PollRequest()
    {
        if (!_request.IsCompleted)
            return;

        if (_request.Status == StatusCode.Failure)
        {
            EditorApplication.update -= PollRequest;
            Finish(_request.Error.message);
            return;
        }

        // 正常情况下脚本重载会销毁当前实例，未发生重载时仍需释放菜单。
        if (_reloadDeadline == 0)
            _reloadDeadline = EditorApplication.timeSinceStartup + ReloadTimeout;
        var enable = SessionState.GetString(PendingKey, "") == HybridMenu;
        if (AppConfig.HybridClrEnabled != enable && EditorApplication.timeSinceStartup < _reloadDeadline)
            return;

        EditorApplication.update -= PollRequest;
        Finish(null);
    }

    [InitializeOnLoadMethod]
    private static void ResumeSwitch()
    {
        if (!string.IsNullOrEmpty(SessionState.GetString(PendingKey, "")))
            EditorApplication.delayCall += () => Finish(null);
    }

    private static void Finish(string failure)
    {
        var enable = SessionState.GetString(PendingKey, "") == HybridMenu;
        var restoreEnabled = SessionState.GetBool(RestoreEnabledKey, false);
        SessionState.EraseString(PendingKey);
        SessionState.EraseBool(RestoreEnabledKey);

        try
        {
            if (failure != null)
                throw new InvalidOperationException(failure);
            VerifyMode(enable);
        }
        catch (Exception ex)
        {
            Debug.LogError($"代码模式切换未完成，请核对 Packages 中的插件和适配包后重试。{ex.Message}");
            if (restoreEnabled && AppConfig.HybridClrEnabled)
                HybridBuilderWindow.GetBuildTools().Enabled = true;
        }
    }

    private static void VerifyMode(bool enable)
    {
        var plugin = PackageInfo.FindForPackageName(PluginName);
        var adapter = PackageInfo.FindForPackageName(AdapterName);
        if (AppConfig.HybridClrEnabled != enable || (plugin != null) != enable || (adapter != null) != enable)
            throw new InvalidOperationException("安装的包与编译模式不一致。");

        if (!enable)
        {
            // 仅移除本工程插件留下的进程级覆盖，不改用户自定义的 IL2CPP 路径。
            var path = Environment.GetEnvironmentVariable("UNITY_IL2CPP_PATH");
            var local = Path.GetFullPath($"HybridCLRData/LocalIl2CppData-{Application.platform}/il2cpp");
            if (!string.IsNullOrEmpty(path) && Path.GetFullPath(path) == local)
                Environment.SetEnvironmentVariable("UNITY_IL2CPP_PATH", null);
            Debug.Log("当前为普通模式。打开 StartScene 即可 Play，无需生成 DLL。");
            return;
        }

        // 防止同名包或旧工作区的外部路径被当成本工程验证过的组合。
        if (plugin.git?.hash != PluginCommit ||
            !string.Equals(Path.GetFullPath(adapter.resolvedPath), Path.GetFullPath(AdapterPath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"请核对插件提交 {PluginCommit} 和项目适配包路径 {AdapterPath}。");

        var tools = HybridBuilderWindow.GetBuildTools();
        if (!tools.IsHotUpdateConfigured)
            throw new InvalidOperationException("请在 HybridCLR Settings 中配置 HotUpdate 热更新程序集。");

        // Git 只保存目录的 .meta，恢复收集路径供原有构建工具使用。
        Directory.CreateDirectory($"Assets/{AppConfig.PatchedAOTDLLPath}");
        Directory.CreateDirectory($"Assets/{AppConfig.HotUpdateDLLPath}");
        AssetDatabase.Refresh();
        if (!tools.Enabled)
            tools.Enabled = true;
        Debug.Log("已启用 HybridCLR。编辑器 Play 使用本地编译程序集。" +
            (tools.IsInstalled ? "本地工具链已安装。" : "构建热更主包前请运行 HybridCLR/Installer。"));
    }
}
