namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스전에서 나는 소리. 에셋에 번호로 저장되므로 새 소리는 맨 뒤에 넣는다.</summary>
    public enum BossSound
    {
        None,
        // 공통
        CommonBossHit, CommonProjHit, CommonProjWall,
        // 플레이어
        PlHit,
        // 나팔벌레
        StDeath, StRoar, StRoarHit, StSpit, StStagger, StSuction, StSuctionHit, StSuctionHold,
        // 촌충
        TaAcid, TaAcidHit, TaAcidWall, TaDash, TaDashHit, TaDashPrepare, TaDeath, TaFire, TaMiniAttack, TaMiniDeath, TaSpawn,
        // 물곰
        TdArmor, TdDashAccel, TdDeath, TdFlip, TdJump, TdLand, TdRecover, TdStomp, TdSwell, TdSwipe, TdVulnerable, TdWall,
        // 히드라
        HyBarrier, HyDeath, HyRadial, HyRegen, HyStop, HySweep, HyThrust, HyThrustHit, HyWeed,
        // 아메바 군체
        CoAttach, CoAttachLaunch, CoDissolve, CoMerge, CoPull, CoSplit, CoTendril, CoTendrilHit,
        // 투판바이러스
        ViChase, ViDeath, ViDissolve, ViInfect, ViInfectStab, ViReverseOff, ViReverseOn, ViShot, ViStab, ViStabHit, ViSweep,
        // 나팔벌레 (나중에 더한 것)
        StSlam, StSplitReady, StSplit,
    }
}
