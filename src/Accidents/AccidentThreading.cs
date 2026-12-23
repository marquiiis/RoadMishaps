using System;
using System.Diagnostics;
using ICities;

namespace RoadMishaps
{
    public class AccidentThreading : ThreadingExtensionBase
    {
        public static volatile bool ForceNow;

        private const double CheckEvery = 1.0;
        private const double MaxDeltaSeconds = 0.25;
        private const double MaxMinGap = 30.0;
        private const int PickAttempts = 8;
        private const double VersionReportDelay = 5.0;
        private const string RainReason = "heavy rain";

        private readonly Random rnd = new Random();
        private Stopwatch watch;
        private double lastNow;
        private double sinceLast;
        private double checkTimer;
        private double progress;
        private double jitter;
        private bool wasHeavyRain;
        private bool heavyRainPending;
        private bool versionReported;

        public override void OnCreated(IThreading threading)
        {
            base.OnCreated(threading);
            Accidents.Reset();
            Notifier.Threading = threading;
            watch = Stopwatch.StartNew();
            lastNow = 0;
            sinceLast = 0;
            checkTimer = 0;
            progress = 0;
            jitter = NewJitter();
            wasHeavyRain = false;
            heavyRainPending = false;
            versionReported = false;
            ForceNow = false;
            Swerves.Reset();
            // CameraWatch.Reset();
        }

        public override void OnReleased()
        {
            ModUI.Destroy();
            Notifier.Threading = null;
            Accidents.Reset();
            base.OnReleased();
        }

        public override void OnUpdate(float realTimeDelta, float simulationTimeDelta)
        {
            ModUI.Update();
            // CameraWatch.Update(realTimeDelta);
        }

        public override void OnBeforeSimulationFrame()
        {
            double now = watch.Elapsed.TotalSeconds;
            double dt = Math.Min(now - lastNow, MaxDeltaSeconds);
            lastNow = now;

            if (threadingManager.simulationPaused)
            {
                return;
            }

            if (!versionReported && now >= VersionReportDelay)
            {
                versionReported = true;
                VersionCheck.Report();
            }

            Accidents.Tick(dt);
            AccidentWarning.Step(dt);

            if (!Settings.ModEnabled.value)
            {
                ForceNow = false;
                Swerves.Open = false;
                return;
            }

            if (AccidentWarning.Pending)
            {
                ForceNow = false;
                return;
            }

            sinceLast += dt;
            checkTimer += dt;

            double swerveGap = Math.Max(Settings.MinIntervalSeconds, Settings.IntervalSeconds.value) * 0.5;
            Swerves.Open = Accidents.ActiveCount < Settings.MaxAccidents.value && sinceLast >= swerveGap;
            ushort swerve = Swerves.Take();
            if (swerve != 0 && !ForceNow && Swerves.Open && Candidates.CanSwerveCrash(swerve))
            {
                Settings.Log("Accident (sudden lane change): vehicle " + swerve + ".");
                Accidents.CreateCollision(swerve);
                MarkCreated();
                return;
            }

            bool forced = ForceNow;
            if (!forced && checkTimer < CheckEvery)
            {
                return;
            }

            double elapsed = checkTimer;
            checkTimer = 0;
            double rain = Candidates.RainLevel();

            string reason = forced ? "forced" : DueReason(elapsed, rain);
            if (reason == null)
            {
                return;
            }

            ushort vehicle;
            byte density;
            if (!PickVehicle(forced, out vehicle, out density))
            {
                if (forced)
                {
                    ForceNow = false;
                    Notifier.Say(Lang.Get(Txt.NoCarForTest), true);
                }
                return;
            }

            Settings.Log("Accident (" + reason + "): density " + density + ", rain " + rain.ToString("0.00"));
            if (Settings.WarnSeconds.value > 0)
            {
                AccidentWarning.Start(vehicle, forced, reason == RainReason, Settings.WarnSeconds.value);
                MarkCreated();
                return;
            }
            if (reason == RainReason)
            {
                Accidents.CreateCollision(vehicle);
            }
            else
            {
                Accidents.Create(vehicle, forced);
            }
            MarkCreated();
        }

        private void MarkCreated()
        {
            sinceLast = 0;
            progress = 0;
            jitter = NewJitter();
            heavyRainPending = false;
            ForceNow = false;
            Swerves.Open = false;
        }

        private string DueReason(double elapsed, double rain)
        {
            bool heavy = rain >= Candidates.HeavyRain;
            heavyRainPending = heavy && (heavyRainPending || !wasHeavyRain);
            wasHeavyRain = heavy;

            if (Accidents.ActiveCount >= Settings.MaxAccidents.value)
            {
                return null;
            }

            double interval = Math.Max(Settings.MinIntervalSeconds, Settings.IntervalSeconds.value);
            progress += elapsed * Candidates.RainMultiplier(rain);
            // progress += elapsed * Candidates.RainMultiplier(rain) * (CameraWatch.Focused ? CameraWatch.Multiplier : 1.0);

            if (heavyRainPending)
            {
                return RainReason;
            }
            if (progress >= interval * jitter && sinceLast >= Math.Min(MaxMinGap, interval * 0.5))
            {
                return "interval";
            }
            return null;
        }

        private static bool PickVehicle(bool forced, out ushort vehicle, out byte density)
        {
            vehicle = 0;
            density = 0;

            for (int attempt = 0; attempt < PickAttempts; attempt++)
            {
                ushort v;
                byte d;
                if (!Candidates.TryPick(out v, out d))
                {
                    break;
                }
                if (!forced && !Reachability.IsServiceable(v))
                {
                    continue;
                }
                if (vehicle == 0)
                {
                    vehicle = v;
                    density = d;
                }
                // melhor um carro com outro perto, ai da batida de dois
                if (Candidates.FindPartner(v) != 0)
                {
                    vehicle = v;
                    density = d;
                    break;
                }
            }
            return vehicle != 0;
        }

        // 15% pra mais ou pra menos, pra nao ter hora marcada
        private double NewJitter()
        {
            return 0.85 + 0.30 * rnd.NextDouble();
        }
    }
}
