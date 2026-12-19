using System;
using System.Collections.Generic;
using PenguinDash.Core;
using Xunit;

public class ConfigTests
{
    [Fact]
    public void GddNumbersMatch()
    {
        var c = GameConfig.Standard;
        Assert.Equal(3, c.LaneCount);
        Assert.Equal(0.10, c.LaneSwitchDuration);
        Assert.Equal(0.12, c.InputBufferDuration);
        Assert.Equal(0.65, c.SlideDuration);
        Assert.Equal(1, c.AirJumpCount);
        Assert.Equal(3, c.BaseHearts);
        Assert.Equal(1.2, c.HitInvincibilityDuration);
        Assert.Equal(500, c.CheckpointInterval);
        Assert.Equal(5.0, c.FeverDuration);
        Assert.Equal(1.6, c.FeverSpeedMultiplier);
        Assert.Equal(0.06, c.HitStopDuration);
        Assert.Equal(10, c.FishJellyScore);
        Assert.Equal(50, c.GoldenAnchovyScore);
        Assert.Equal(1, c.GoldenAnchovyCoins);
    }

    [Fact]
    public void SpeedCurveFollowsZoneTable()
    {
        Assert.Equal(18, SpeedCurve.BaseSpeed(0), 6);
        Assert.Equal(20, SpeedCurve.BaseSpeed(250), 6);
        Assert.Equal(22, SpeedCurve.BaseSpeed(500), 6);
        Assert.Equal(34, SpeedCurve.BaseSpeed(2000), 6);
        Assert.Equal(40, SpeedCurve.BaseSpeed(9999), 6);
        Assert.Equal(1, SpeedCurve.ZoneIndex(500));
        Assert.Equal(4, SpeedCurve.ZoneIndex(5000));
    }
}

public class SteeringTests
{
    static readonly GameConfig C = GameConfig.Standard;
    const double Dt = 1.0 / 120;

    static void Run(PlayerState p, double seconds, List<PlayerAction> a)
    {
        int n = (int)Math.Round(seconds / Dt);
        for (int i = 0; i < n; i++) p.Step(Dt, C, a);
    }

    [Fact]
    public void SwipeReaches90PercentWithinGddLaneTime()
    {
        var p = new PlayerState();
        var a = new List<PlayerAction>();
        p.Handle(PlayerInput.Right, C, a);
        Run(p, 0.10, a);
        Assert.InRange(p.LateralX, 0.88, 1.0);
        Run(p, 0.3, a);
        Assert.Equal(1.0, p.LateralX, 3);
    }

    [Fact]
    public void SpringNeverOvershootsAndMovesMonotonically()
    {
        var p = new PlayerState();
        var a = new List<PlayerAction>();
        p.Handle(PlayerInput.Right, C, a);
        double last = 0;
        for (int i = 0; i < 120; i++)
        {
            p.Step(Dt, C, a);
            Assert.True(p.LateralX >= last - 1e-9);
            Assert.True(p.LateralX <= 1.0 + 1e-9);
            last = p.LateralX;
        }
    }

    [Fact]
    public void RapidDoubleSwipeIsNotSwallowedAndKeepsVelocity()
    {
        var p = new PlayerState();
        var a = new List<PlayerAction>();
        p.Handle(PlayerInput.Left, C, a);
        Run(p, 0.03, a);
        double vBefore = p.LateralVelocity;
        p.Handle(PlayerInput.Left, C, a); // 이미 왼쪽 끝: 무시
        p.Handle(PlayerInput.Right, C, a);
        p.Handle(PlayerInput.Right, C, a);
        Assert.Equal(Lane.Right, p.Lane);
        p.Step(Dt, C, a);
        // 방향이 바뀌어도 속도가 한 스텝에 순간 반전되지 않음(연속)
        Assert.True(Math.Abs(p.LateralVelocity - vBefore) < 30);
        Run(p, 0.5, a);
        Assert.Equal(1.0, p.LateralX, 3);
        Assert.Null(p.BufferedInput);
    }

    [Fact]
    public void DragFollowsTargetContinuously()
    {
        var p = new PlayerState { Steering = SteeringMode.Drag };
        var a = new List<PlayerAction>();
        p.SetSteerTarget(0.37);
        Run(p, 0.3, a);
        Assert.Equal(0.37, p.LateralX, 3);
        Assert.Equal(Lane.Center, p.CollisionLane);
        p.SetSteerTarget(5);
        Run(p, 0.3, a);
        Assert.Equal(1.0, p.LateralX, 3);
        Assert.Equal(Lane.Right, p.CollisionLane);
    }

    [Fact]
    public void JumpDoubleJumpAndDiveIntoSlide()
    {
        var p = new PlayerState();
        var a = new List<PlayerAction>();
        p.Handle(PlayerInput.Jump, C, a);
        Run(p, 0.1, a);
        p.Handle(PlayerInput.Jump, C, a);
        Assert.Contains(PlayerAction.DoubleJump, a);
        p.Handle(PlayerInput.Jump, C, a); // 3번째: 버퍼
        Assert.Equal(PlayerInput.Jump, p.BufferedInput);
        p.Handle(PlayerInput.Slide, C, a);
        Assert.Contains(PlayerAction.Dive, a);
        Run(p, 0.5, a);
        // 급강하 착지 → 슬라이드 연결. 버퍼에 남은 점프는 착지 직후 0.12s 안이면 이어서 발동(GDD 입력 버퍼).
        Assert.Contains(PlayerAction.Land, a);
        Assert.Contains(PlayerAction.Slide, a);
    }

    [Fact]
    public void GroundSlideLastsGddDuration()
    {
        var p = new PlayerState();
        var a = new List<PlayerAction>();
        p.Handle(PlayerInput.Slide, C, a);
        Run(p, 0.6, a);
        Assert.True(p.IsSliding);
        Run(p, 0.1, a);
        Assert.False(p.IsSliding);
    }
}

public class WorldTests
{
    [Fact]
    public void SameSeedSameTrack()
    {
        var a = new GameWorld(GameConfig.Standard, 42);
        var b = new GameWorld(GameConfig.Standard, 42);
        Assert.Equal(a.Objects.Count, b.Objects.Count);
        for (int i = 0; i < a.Objects.Count; i++) Assert.Equal(a.Objects[i], b.Objects[i]);
    }

    [Fact]
    public void SpawnerNeverBlocksAllThreeLanesWithHoles()
    {
        for (ulong seed = 1; seed < 40; seed++)
        {
            var objects = new List<TrackObject>();
            var s = new TrackSpawner(seed);
            s.Fill(3000, objects);
            var holesAt = new Dictionary<double, int>();
            foreach (var o in objects)
                if (o.Kind == TrackObjectKind.IceHole)
                    holesAt[o.Distance] = holesAt.TryGetValue(o.Distance, out var n) ? n + 1 : 1;
            foreach (var kv in holesAt) Assert.True(kv.Value <= 2);
        }
    }

    [Fact]
    public void StandingStillEventuallyLosesAllHeartsAndSessionEnds()
    {
        var s = new GameSession(GameConfig.Standard, 7);
        Assert.True(s.Send(GameEvent.Start));
        for (int i = 0; i < 120 * 120 && s.Phase == GamePhase.Running; i++) s.Advance(1.0 / 120);
        Assert.Equal(GamePhase.GameOver, s.Phase);
        Assert.Equal(0, s.World.Hearts);
    }

    [Fact]
    public void RetryStartsFreshWorldImmediately()
    {
        var s = new GameSession(GameConfig.Standard, 7);
        s.Send(GameEvent.Start);
        s.World.ForceDefeat();
        s.Advance(1.0 / 60);
        Assert.Equal(GamePhase.GameOver, s.Phase);
        var oldSeed = s.CurrentSeed;
        Assert.True(s.Send(GameEvent.Retry));
        Assert.Equal(GamePhase.Running, s.Phase);
        Assert.NotEqual(oldSeed, s.CurrentSeed);
        Assert.Equal(3, s.World.Hearts);
        Assert.Equal(0, s.World.Distance);
    }

    [Fact]
    public void FixedTimestepIsRefreshRateIndependent()
    {
        var a = new GameSession(GameConfig.Standard, 3);
        var b = new GameSession(GameConfig.Standard, 3);
        a.Send(GameEvent.Start); b.Send(GameEvent.Start);
        for (int i = 0; i < 60 * 3; i++) a.Advance(1.0 / 60);
        for (int i = 0; i < 120 * 3; i++) b.Advance(1.0 / 120);
        Assert.Equal(a.World.Distance, b.World.Distance, 6);
    }

    [Fact]
    public void JellyLineIsCollectedWhenSteeringOntoIt()
    {
        var w = new GameWorld(GameConfig.Standard, 11);
        // 첫 젤리 레인으로 미리 이동해 두고 달리면 점수가 오른다
        TrackObject first = default;
        foreach (var o in w.Objects) if (o.Kind == TrackObjectKind.FishJelly) { first = o; break; }
        w.Player.Steering = SteeringMode.Drag;
        w.SetSteerTarget(first.Lane.Value.Offset());
        while (w.Distance < first.Distance + 1 && !w.IsDefeated) w.Step(1.0 / 120);
        Assert.True(w.Score >= 10);
    }
}

public class JumpClearanceTests
{
    [Theory]
    [InlineData(1.0)]
    [InlineData(4.0)]
    [InlineData(8.0)]
    public void JumpingBeforeIceHoleAvoidsHit(double jumpMetersBefore)
    {
        var (w, hole) = ItemAndDifficultyTests.WorldWithItem(TrackObjectKind.IceHole);
        w.Player.Steering = SteeringMode.Drag;
        w.SetSteerTarget(hole.Lane.Value.Offset());
        bool jumped = false;
        while (w.Distance < hole.Distance + 4)
        {
            if (!jumped && w.Distance >= hole.Distance - jumpMetersBefore) { w.Handle(PlayerInput.Jump); jumped = true; }
            w.Step(1.0 / 120);
            foreach (var e in w.Events) Assert.False(e.Type == WorldEventType.Hit && e.Kind == TrackObjectKind.IceHole, $"hit at {w.Distance:0.0}");
            w.ClearFrameEvents();
        }
    }
}

public class ItemAndDifficultyTests
{
    internal static (GameWorld w, TrackObject item) WorldWithItem(TrackObjectKind kind)
    {
        for (ulong seed = 1; seed < 500; seed++)
        {
            var w = new GameWorld(GameConfig.Standard, seed);
            // 아이템은 4~7패턴마다 나오므로 조금 달려서 찾는다 (거리만 앞으로)
            for (int k = 0; k < 120 * 40 && !w.IsDefeated; k++)
            {
                foreach (var o in w.Objects)
                    if (o.Kind == kind && o.Distance > w.Distance + 20) return (w, o);
                w.Step(1.0 / 120);
                w.ClearFrameEvents();
            }
        }
        throw new Exception("no item");
    }

    static void RunTo(GameWorld w, double distance)
    {
        while (w.Distance < distance && !w.IsDefeated) { w.Step(1.0 / 120); }
    }

    [Fact]
    public void BoostPadSpeedsUpBy35Percent()
    {
        var (w, pad) = WorldWithItem(TrackObjectKind.BoostPad);
        w.Player.Steering = SteeringMode.Drag;
        w.SetSteerTarget(pad.Lane.Value.Offset());
        RunTo(w, pad.Distance + 0.5);
        Assert.True(w.BoostRemaining > 1.3);
        w.Step(1.0 / 120);
        Assert.Equal(SpeedCurve.BaseSpeed(w.Distance) * 1.35, w.Speed, 1);
    }

    [Fact]
    public void MagnetCollectsJelliesInEveryLane()
    {
        var (w, magnet) = WorldWithItem(TrackObjectKind.Magnet);
        w.Player.Steering = SteeringMode.Drag;
        w.SetSteerTarget(magnet.Lane.Value.Offset());
        RunTo(w, magnet.Distance - 0.5);
        int before = w.JelliesCollected;
        RunTo(w, magnet.Distance + 0.5);
        Assert.True(w.MagnetRemaining > 5.5);
        RunTo(w, magnet.Distance + 30); // 뒤따르는 세 레인 젤리 18개
        Assert.True(w.JelliesCollected - before >= 15, $"{w.JelliesCollected - before}");
    }

    [Fact]
    public void PropellerIgnoresIceHoles()
    {
        var (w, prop) = WorldWithItem(TrackObjectKind.Propeller);
        w.Player.Steering = SteeringMode.Drag;
        w.SetSteerTarget(prop.Lane.Value.Offset());
        RunTo(w, prop.Distance + 0.5);
        Assert.True(w.IsFlying);
        int hearts = w.Hearts;
        // 비행 중 균열 위를 지나도 하트가 줄지 않는다: 균열 하나를 강제로 앞에 두고 달린다
        double end = w.Distance + 4 * w.Speed * 0.9;
        while (w.Distance < end && w.IsFlying)
        {
            foreach (var o in w.Objects)
                if (o.Kind == TrackObjectKind.IceHole && o.Lane.HasValue && o.Distance > w.Distance) { w.SetSteerTarget(o.Lane.Value.Offset()); break; }
            w.Step(1.0 / 120);
            foreach (var e in w.Events) Assert.False(e.Type == WorldEventType.Hit && e.Kind == TrackObjectKind.IceHole);
            w.ClearFrameEvents();
        }
    }

    [Fact]
    public void DifficultyIsRandomPerRunWithinRange()
    {
        var seen = new HashSet<int>();
        for (ulong seed = 1; seed < 50; seed++)
        {
            var s = new TrackSpawner(seed);
            Assert.InRange(s.Difficulty, 0.7, 1.3);
            seen.Add((int)(s.Difficulty * 10));
        }
        Assert.True(seen.Count >= 4);
    }

    [Fact]
    public void ItemsAppearRegularly()
    {
        var objects = new List<TrackObject>();
        new TrackSpawner(9).Fill(3000, objects);
        int items = 0;
        foreach (var o in objects) if (o.Kind.IsItem()) items++;
        Assert.InRange(items, 5, 200);
    }
}
