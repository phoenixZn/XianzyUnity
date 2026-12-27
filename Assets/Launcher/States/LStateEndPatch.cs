namespace Launcher
{
    /// <summary>
    /// 补丁完成状态
    /// </summary>
    public class LStateEndPatch : LauncherState
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 启动时确定，仅在最后一个包完成后使用。
        private readonly string _afterPatchStateID;

        /// <summary>
        /// 指定所有包完成后进入的代码加载或默认资源包设置状态。
        /// </summary>
        public LStateEndPatch(string afterPatchStateID)
        {
            _afterPatchStateID = afterPatchStateID;
        }

        //////////////////////////////////////////////////////////////////////////
        /// LauncherState:override

        public override void Enter()
        {
            base.Enter();
            var packageName = (string)_contextRef.GetBlackboardValue(LSVKey.LSV_PackageName);
            _contextRef.LogInfo($"xCore: LState {packageName} is patch completed");
            // 通知外部补丁完成
            var isCompleted = _contextRef.GetBlackboardValue(LSVKey.LSV_IsPackageCompleted, false);
            if (!(bool)isCompleted)
            {
                _contextRef.SetBlackboardValue(LSVKey.LSV_IsPackageCompleted, true);
            }
        }

        public override void Leave()
        {
            base.Leave();
        }

        public override void Update(float dt)
        {
            base.Update(dt);
        }

        /// <summary>
        /// 有剩余包时继续初始化下一包，否则进入启动器选定的后续状态。
        /// </summary>
        public override string CheckTransitions()
        {
            // 检查是否还有下一个包需要处理
            var hasNextPackage = _contextRef.GetBlackboardValue(LSVKey.LSV_HasNextPackage, false);
            if ((bool)hasNextPackage)
            {
                // 更新到下一个包的信息
                var currentIndex = (int)_contextRef.GetBlackboardValue(LSVKey.LSV_CurrentPackageIndex, 0);
                var totalCount = (int)_contextRef.GetBlackboardValue(LSVKey.LSV_TotalPackageCount, 0);
                currentIndex++;
                
                // 从黑板获取包列表（需要Launcher设置）
                var packageList = _contextRef.GetBlackboardValue(LSVKey.LSV_PackageList) as System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>;
                if (packageList != null && currentIndex < packageList.Count)
                {
                    var nextPackage = packageList[currentIndex];
                    _contextRef.SetBlackboardValue(LSVKey.LSV_PackageName, nextPackage.Key);
                    _contextRef.SetBlackboardValue(LSVKey.LSV_Version, nextPackage.Value);
                    _contextRef.SetBlackboardValue(LSVKey.LSV_CurrentPackageIndex, currentIndex);
                    _contextRef.SetBlackboardValue(LSVKey.LSV_HasNextPackage, currentIndex < packageList.Count - 1);
                    _contextRef.SetBlackboardValue(LSVKey.LSV_IsPackageCompleted, false);
                    return "LS_InitPackage"; // 处理下一个包
                }
            }
            
            return _afterPatchStateID;
        }
    }
}
