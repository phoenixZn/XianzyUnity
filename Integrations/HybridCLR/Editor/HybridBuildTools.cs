using HybridCLR.Editor;
using HybridCLR.Editor.Installer;

/// <summary>将工程构建操作转发到 HybridCLR 插件和原有热更新构建管线。</summary>
public sealed class HybridBuildTools : IHybridBuildTools
{
    //////////////////////////////////////////////////////////////////////////
    /// IHybridBuildTools:

    /// <inheritdoc/>
    public bool Enabled
    {
        get => SettingsUtil.Enable;
        set => SettingsUtil.Enable = value;
    }

    /// <inheritdoc/>
    public bool IsHotUpdateConfigured => SettingsUtil.HotUpdateAssemblyNamesExcludePreserved.Contains("HotUpdate");

    /// <inheritdoc/>
    public bool IsInstalled
    {
        get
        {
            // 与插件构建前检查一致，升级插件后旧工具链也需要重新安装。
            var installer = new InstallerController();
            return installer.HasInstalledHybridCLR() && installer.InstalledLibil2cppVersion == installer.PackageVersion;
        }
    }

    /// <inheritdoc/>
    public bool CheckAccessMissingMetadata() => BuildHelper.CheckAccessMissingMetadata();

    /// <inheritdoc/>
    public bool BuildAPK(string outputPath, string version) => BuildHelper.BuildAPK(outputPath, version);

    /// <inheritdoc/>
    public bool BuildScriptPackage(HybridScriptableBuildParameters parameters)
    {
        return new HybrdiScriptableBuildPipeline().Run(parameters, true).Success;
    }
}
