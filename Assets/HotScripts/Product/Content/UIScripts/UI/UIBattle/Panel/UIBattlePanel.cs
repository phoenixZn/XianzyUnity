
using System.Collections.Generic;
using System.Collections;
using UnityEngine;



namespace Xease.UI
{
    /// <summary>战斗面板。返回资格和状态切换由当前游戏环境的交互对象处理。</summary>
    [UIBaseHandler(UIPanelName.UIBattle)]
    public partial class UIBattlePanel : UIPanelBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// UIPanelBase:override

        public override void InitializeParams(UIParams uiParam)
        {
            base.InitializeParams(uiParam);
            layerId = UILayerId.Panel;
            // TODO ： 如果没有view，下面这行删除
            ViewNameList ??= new List<string>();
        }
        
        public override IEnumerator Prepare()
        {
            yield break;
        }
        
        public override void onCreate()
        {
            base.onCreate();
        }

        /// <summary>每次显示战斗面板时刷新返回按钮。</summary>
        public override void onShow(object[] objs)
        {
            base.onShow(objs);
            var flow = ((GEnvProduct)GEnv.Inst).FlowInteraction;
            ExitBtn.interactable = flow.Read().ExitBattle.IsAvailable;
        }

        public override void onHide()
        {
            base.onHide();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        /// <summary>提交返回主页意图，面板显隐由环境状态管理。</summary>
        public void OnClickExitBtn(GameObject obj)
        {
            // ClickEventTrigger 独立于按钮的 interactable，点击时仍须重新校验。
            var flow = ((GEnvProduct)GEnv.Inst).FlowInteraction;
            var result = flow.Submit(FlowAction.ExitBattle);
            if (result.Status != FlowStatus.Applied)
                G.LogWarning($"主流程操作未生效，结果 {result.Status}，原因 {result.Reason}");
        }
        
        
    }
}
