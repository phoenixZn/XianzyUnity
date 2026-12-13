
using System.Collections.Generic;
using System.Collections;
using UnityEngine;



namespace Xease.UI
{
    /// <summary>主页面板。开战资格和状态切换由当前游戏环境的交互对象处理。</summary>
    [UIBaseHandler(UIPanelName.UIMain)]
    public partial class UIMainPanel : UIPanelBase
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

        /// <summary>每次显示主页时刷新开战按钮，包括从面板栈恢复时。</summary>
        public override void onShow(object[] objs)
        {
            base.onShow(objs);
            var flow = ((GEnvProduct)GEnv.Inst).FlowInteraction;
            StartBtnBtn.interactable = flow.Read().StartBattle.IsAvailable;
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

        public void OnClickTestBtn(GameObject obj)
        {
            G.UI.Show(UIPanelName.UIMsgList);
        }
        
        
        public void OnClickChallengeBtn(GameObject obj)
        {
            
        }
        
        
        public void OnClickDailyactivitiesBtn(GameObject obj)
        {
            
        }
        
        
        public void OnClickSettingBtn(GameObject obj)
        {
            
        }
        
        
        /// <summary>提交开战意图，面板显隐由环境状态管理。</summary>
        public void OnClickStartBtnBtn(GameObject obj)
        {
            // ClickEventTrigger 独立于按钮的 interactable，点击时仍须重新校验。
            var flow = ((GEnvProduct)GEnv.Inst).FlowInteraction;
            var result = flow.Submit(FlowAction.StartBattle);
            if (result.Status != FlowStatus.Applied)
                G.LogWarning($"主流程操作未生效，结果 {result.Status}，原因 {result.Reason}");
        }
        
        
    }
}
