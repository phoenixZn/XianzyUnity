namespace Xease.CoreGame
{
    //CustomLogic 带有外部约定性质的Key便捷记录在这里。通常是：
    //  1、初始化逻辑时，就约好的可变黑板值。
    //  2、节点约定好占有的 Key。
    // 注意： 纯内部逻辑的黑板临时变量，不必刻意记录在这 ！！！
    // 注意： 纯静态的配置数据，通常用 LogicConfig、NodeCfg，不记黑板
    // 注意： 运行时必备（没有就不能运行的数据）且不会被修改的数据，通常用 LogicGenInfo，不记黑板
    public partial class CvKey
    {
        //主状态机
        public const string CV_BornLogicIdList = "CV_BornLogicIdList";  //出生逻辑列表
        public const string CV_BornBuffIdList = "CV_BornBuffIdList";  //出生Buff列表
        public const string CV_DeathFx = "CV_DeathFx";
        public const string CV_DeathSound = "CV_DeathSound";

        // 序列帧角色的帧包地址，命令行宿主用同名 JSON 读取。
        public const string CV_FramePackLocation = nameof(CV_FramePackLocation);
        // 帧包切图表中的身体图集键及对应的贴图资源地址。
        public const string CV_FrameBodyAtlasKey = nameof(CV_FrameBodyAtlasKey);
        public const string CV_FrameBodyAtlasLocation = nameof(CV_FrameBodyAtlasLocation);
        // 每个世界单位对应的像素数，切图与帧内偏移共用。
        public const string CV_FramePixelsPerUnit = nameof(CV_FramePixelsPerUnit);
        // 角色在同一排序层内的绘制顺序。
        public const string CV_FrameDisplaySortingOrder = nameof(CV_FrameDisplaySortingOrder);
        // 序列帧角色的初始朝向，负值向左。
        public const string CV_FrameFacing = nameof(CV_FrameFacing);
        // Playing 为同场序列帧角色提供的接触检测与公共时钟。
        public const string CV_FrameContacts = nameof(CV_FrameContacts);

        //模式、关卡
        public const string CV_LevelCfgTid = "CV_LevelCfgTid";    //关卡TID
        public const string CV_GameOverReason = "CV_GameOverReason";    //游戏结束原因
        public const string CV_HeroEntityID = "CV_HeroEntityID";
        public const string CV_HeroEntityRef = "CV_HeroEntityRef";

        public const string CV_GameModeCurState = "CV_GameModeCurState"; // 模式当前状态
        public const string CV_ExpCfg = "CV_ExpCfg"; // 模式经验数值配置

        //玩家
        public const string CV_TowerTid = "CV_TowerTid";
        public const string CV_BattleUnitTid = "CV_BattleUnitTid";
        public const string CV_AttributeValuef = "CV_AttributeValuef";
        public const string CV_AttributeKey = "CV_AttributeKey";

        
        //技能
        public const string CV_SkillTid = "CV_SkillTid";
        public const string CV_SkillDmageRate = "CV_SkillDmageRate";
        public const string CV_DamageType = "CV_DamageType";
        public const string CV_SkillLevel = "CV_SkillLevel";
        public const string CV_SpawnSbjTid = "CV_SpawnSbjTid";
        public const string CV_SpawnSbjCount = "CV_SpawnSbjCount";
        public const string CV_SearchRange = "CV_SearchRange";
        public const string CV_TargetEid = "CV_TargetEid";
        public const string CV_TargetPos = "CV_TargetPos";
        public const string CV_TargetDir = "CV_TargetDir";
        public const string CV_HitWhiteList = "CV_HitWhiteList";


        // 子物体
        public const string CV_SbjMoveSpeed = "CV_SbjMoveSpeed";
        public const string CV_SbjTargetPos = "CV_SbjTargetPos"; // 子物体生成时的目标位置
        public const string CV_SbjInitPos = "CV_SbjInitPos"; // 子物体生成时的初始位置
        public const string CV_SbjHitFxRes = "CV_SbjHitFxRes"; // 子物体碰撞特效
        public const string CV_SbjDuration = "CV_SbjDuration"; // 持续时间
        public const string CV_SpawnSobjListOnHit = "CV_SpawnSobjListOnHit";    //子物体碰撞产生子物体
        public const string CV_BuffListOnHit = "CV_BuffListOnHit";  //子物体碰撞，给被碰者附加Buff


        // Buff
        public const string CV_BuffDuration = "CV_BuffDuration"; // Buff持续时间
        public const string CV_BuffMaxLevel = "CV_BuffMaxLevel";  //buff最大等级
        public const string CV_DisperseBuffList = "CV_DisperseBuffList"; //驱散buff列表
    }
}
