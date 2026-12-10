using ActKit.Data;

namespace ActKit.Playback
{
    /// <summary>
    /// 接收 <see cref="FrameAnimator"/> 的播放通知，可在创建播放器时绑定，也可随实体主状态切换。
    /// 回调在 <see cref="FrameAnimator.Play"/> 或 <see cref="FrameAnimator.Tick"/> 内同步发生；回调里可以再次调用 Play 切换动画。
    /// </summary>
    public interface IFramePlaybackListener
    {
        /// <summary>进入某帧时按数据顺序逐个派发该帧的事件。切换动画、更换或解除监听会停止该帧剩余事件的派发。</summary>
        void OnFrameEvent(FrameAnimator animator, FrameEvent frameEvent);

        /// <summary>
        /// 播完末帧时调用。<paramref name="looped"/> 为 true 表示即将回到循环起点，此时尚未进入起点帧；
        /// 回调里切换动画则不再回绕。为 false 表示不循环的动画已停在末帧。
        /// </summary>
        void OnAnimationEnded(FrameAnimator animator, bool looped);
    }
}
