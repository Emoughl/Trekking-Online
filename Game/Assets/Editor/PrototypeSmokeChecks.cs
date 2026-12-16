using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Editor-only smoke checks for WorldClock, trail-label attribution, expedition inventory and active-trip snapshot validation.
    // Pure in-memory: synthetic WorldClock/inventory instances and one hidden,
    // never-saved GameObject per route scenario. No scene is opened or saved, no PlayerPrefs, no journal or save files.
    //
    // Batch: Unity -batchmode -nographics -projectPath <Game> -executeMethod
    //        TrekkingOnline.Prototype.PrototypeSmokeChecks.RunBatch -logFile <log>
    // Exit codes: 0 all pass; 1 at least one check failed; 2 harness setup failed (a private member it reflects on was
    // renamed); 3 unexpected exception; 4 the number of checks run differs from the expected count (never green).
    // Every line starts with [TrekkingSmoke]; failures are logged as errors with a check id and a hint.
    public static class PrototypeSmokeChecks
    {
        private const string Tag = "[TrekkingSmoke]";
        // Update when adding or removing a check: a run that executes a different number of checks is not a pass.
        private const int ExpectedCheckCount = 53;

        public const int ExitPass = 0;
        public const int ExitCheckFailed = 1;
        public const int ExitSetupFailed = 2;
        public const int ExitException = 3;
        public const int ExitCountMismatch = 4;

        private sealed class SetupException : Exception
        {
            public SetupException(string message) : base(message) { }
        }

        private static int passed;
        private static readonly List<string> failures = new();

        [MenuItem("Tools/Trekking/Run Smoke Checks")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            EditorApplication.Exit(Run());
        }

        public static int Run()
        {
            passed = 0;
            failures.Clear();
            Debug.Log($"{Tag} START WorldClock + PrototypeRoute trail attribution + ExpeditionInventory + ActiveTripSnapshot (expected {ExpectedCheckCount} checks)");
            int code;
            try
            {
                WorldClockChecks();
                RouteChecks();
                InventoryChecks();
                ActiveTripChecks();
                int ran = passed + failures.Count;
                if (failures.Count > 0)
                {
                    code = ExitCheckFailed;
                }
                else if (ran != ExpectedCheckCount)
                {
                    code = ExitCountMismatch;
                    Debug.LogError($"{Tag} FAIL COUNT ran {ran} checks, expected {ExpectedCheckCount}. " +
                        "Update ExpectedCheckCount only after confirming a check was added or removed on purpose.");
                }
                else
                {
                    code = ExitPass;
                }
            }
            catch (SetupException e)
            {
                code = ExitSetupFailed;
                Debug.LogError($"{Tag} SETUP {e.Message}");
            }
            catch (Exception e)
            {
                code = ExitException;
                Debug.LogError($"{Tag} EXCEPTION {e}");
            }

            string verdict = code == ExitPass ? "PASS" : "FAIL";
            string summary = $"{Tag} RESULT {verdict} exit={code} passed={passed} failed={failures.Count} expected={ExpectedCheckCount}";
            if (failures.Count > 0)
            {
                summary += " failedIds=" + string.Join(",", failures);
            }
            if (code == ExitPass) Debug.Log(summary); else Debug.LogError(summary);
            return code;
        }

        private static void Check(string id, bool ok, string what, string detail, string hint)
        {
            if (ok)
            {
                passed++;
                Debug.Log($"{Tag} PASS {id} {what}");
                return;
            }
            failures.Add(id);
            Debug.LogError($"{Tag} FAIL {id} {what}: {detail}. Hint: {hint}");
        }

        private static void InventoryChecks()
        {
            const string hint = "see ExpeditionInventory.cs (bottle capacity, consumption, refill, expedition reset)";
            var inventory = new ExpeditionInventory();
            var startingState = inventory.WaterBottle;
            Check("INV-01", WaterBottleState.ItemId == "water_bottle" && WaterBottleState.CapacitySips == 3
                && startingState.IsFull && startingState.RemainingSips == 3,
                "new expedition has one full three-sip bottle", $"sips={startingState.RemainingSips}", hint);
            Check("INV-02", inventory.TryConsumeWaterSip() && inventory.WaterBottle.RemainingSips == 2
                && startingState.RemainingSips == 3,
                "one sip consumed; prior readout stays unchanged", $"sips={inventory.WaterBottle.RemainingSips}", hint);
            var other = new ExpeditionInventory();
            Check("INV-03", other.WaterBottle.IsFull && inventory.WaterBottle.RemainingSips == 2,
                "two expeditions have isolated starting loadouts", $"new={other.WaterBottle.RemainingSips}", hint);
            Check("INV-04", inventory.TryConsumeWaterSip() && inventory.TryConsumeWaterSip()
                && inventory.WaterBottle.IsEmpty && !inventory.TryConsumeWaterSip() && inventory.WaterBottle.RemainingSips == 0,
                "bottle stays usable only until empty; no underflow", $"sips={inventory.WaterBottle.RemainingSips}", hint);
            Check("INV-05", inventory.TryRefillWaterBottle() && inventory.WaterBottle.IsFull,
                "empty bottle refills to capacity", $"sips={inventory.WaterBottle.RemainingSips}", hint);
            Check("INV-06", !inventory.TryRefillWaterBottle() && inventory.WaterBottle.IsFull,
                "full bottle refill is a no-op", $"sips={inventory.WaterBottle.RemainingSips}", hint);
            inventory.TryConsumeWaterSip();
            inventory.ResetForNewExpedition();
            Check("INV-07", inventory.WaterBottle.IsFull,
                "new expedition resets bottle independently of body condition", $"sips={inventory.WaterBottle.RemainingSips}", hint);
        }

        private static void ActiveTripChecks()
        {
            const string hint = "see ActiveTripSnapshot.cs (required fields and ValleyTrail limits)";
            ActiveTripSnapshot Sample() => new()
            {
                sceneId = ActiveTripSnapshot.ValleySceneId, routeId = ActiveTripSnapshot.ValleyLoopId,
                playerX = 24f, playerY = 20f, playerZ = -34f, playerYaw = 10f,
                cameraView = TripCameraView.ThirdPerson, cameraYaw = 20f, cameraPitch = 4f,
                worldSeconds = 25_200d, worldClockRate = 12f,
                plannedTrail = TripTrail.Gentle, outboundTrail = TripTrail.Gentle, returnTrail = TripTrail.Unassigned,
                checkpointsCompleted = 1, missedJunctionAtLookout = 0, elapsedSeconds = 125d,
                outboundElapsedSeconds = 125d, outboundMeters = 80f, returnMeters = 0f,
                activity = TripActivity.Resting, stamina = 74f, fatigue = 9f, hydration = 64f,
                waterBottleItemId = WaterBottleState.ItemId, remainingWaterSips = 1
            };

            void Expect(string code, string title, bool expected, ActiveTripSnapshot snapshot)
            {
                bool actual = ActiveTripSnapshot.IsValid(snapshot);
                Check(code, actual == expected, title, $"valid={actual}, expected={expected}", hint);
            }

            Expect("SAVE-01", "complete active outbound ValleyTrail snapshot", true, Sample());
            var x = Sample();
            x.checkpointsCompleted = 2;
            x.returnTrail = TripTrail.Direct;
            x.returnMeters = 11f;
            x.elapsedSeconds += 40d;
            x.remainingWaterSips = 0;
            Expect("SAVE-02", "active return-leg snapshot permits empty bottle", true, x);
            x.checkpointsCompleted = 3;
            Expect("SAVE-03", "completed trip cannot enter the active trip slot", false, x);
            x = Sample();
            x.playerX = ValleyTrailLayout.TerrainOrigin.x - 1f;
            Expect("SAVE-04", "position beyond terrain bounds rejected", false, x);
            x = Sample();
            x.cameraYaw = float.NaN;
            Expect("SAVE-05", "non-finite heading (or missing yaw) rejected", false, x);
            x = Sample();
            x.worldSeconds = WorldClock.MaxTotalWorldSeconds + 1d;
            Expect("SAVE-06", "world clock outside supported horizon rejected", false, x);
            x = Sample();
            x.returnMeters = 1f;
            Expect("SAVE-07", "return movement cannot exist before lookout checkpoint", false, x);
            x = Sample();
            x.remainingWaterSips = WaterBottleState.CapacitySips + 1;
            Expect("SAVE-08", "bottle cannot contain more sips than capacity", false, x);
            x = Sample();
            x.routeId = "unknown-region";
            Expect("SAVE-09", "unknown route id rejected", false, x);
            x = Sample();
            x.hydration = float.PositiveInfinity;
            Expect("SAVE-10", "non-finite body condition rejected", false, x);
        }

        // ---- WorldClock -------------------------------------------------------------------------------------------

        private static void WorldClockChecks()
        {
            const string clockHint = "see WorldClock.cs (Advance, DaysElapsed, MinuteOfDay, BoundaryToleranceSeconds)";

            var c = new WorldClock();
            Check("WC-01", c.Rate == 12f && WorldClock.DefaultRate == 12f && c.Hour == 7 && c.Minute == 0 && c.DaysElapsed == 0,
                "default clock is 12x starting 07:00 day 0",
                $"rate={c.Rate} time={c.Hour:00}:{c.Minute:00} day={c.DaysElapsed}", clockHint);

            c.Advance(300d);
            Check("WC-02", c.Hour == 8 && c.Minute == 0 && Math.Abs(c.TotalWorldSeconds - 8 * 3600d) < 1e-6,
                "12x: 300 real s -> exactly 08:00",
                $"got {c.Hour:00}:{c.Minute:00} total={c.TotalWorldSeconds:R}", clockHint);

            var f = new WorldClock();
            bool allTrue = true;
            for (int i = 0; i < 3600; i++) allTrue &= f.Advance(1d / 60d);
            Check("WC-03", allTrue && f.MinuteOfDay == 7 * 60 + 12 && Math.Abs(f.TotalWorldSeconds - (7 * 3600d + 720d)) < 1e-6,
                "12x: 3600 frames of 1/60 s -> 07:12 (no drift below the minute)",
                $"allAdvanced={allTrue} minuteOfDay={f.MinuteOfDay} total={f.TotalWorldSeconds:R}", clockHint);

            var r = new WorldClock(23, 59, 12f);
            r.Advance(4.9d);
            Check("WC-04", r.Hour == 23 && r.Minute == 59 && r.DaysElapsed == 0,
                "rollover: 23:59 + 58.8 world s stays 23:59 day 0",
                $"got {r.Hour:00}:{r.Minute:00} day={r.DaysElapsed}", clockHint);
            r.Advance(0.1d);
            Check("WC-05", r.Hour == 0 && r.Minute == 0 && r.DaysElapsed == 1 && r.SecondsOfDay < 1e-3,
                "rollover: +1.2 world s reaches 00:00 day 1",
                $"got {r.Hour:00}:{r.Minute:00} day={r.DaysElapsed} secondsOfDay={r.SecondsOfDay:R}", clockHint);
            r.Advance(3600d * 24d / 12d);
            Check("WC-06", r.Hour == 0 && r.Minute == 0 && r.DaysElapsed == 2,
                "rollover: one more full day reaches 00:00 day 2",
                $"got {r.Hour:00}:{r.Minute:00} day={r.DaysElapsed}", clockHint);

            var o = new WorldClock(9, 30, 12f);
            o.Advance(10d);
            Check("WC-07", RefusedUnchanged(o, () => o.Advance(double.MaxValue), out string d1),
                "overflow: Advance(double.MaxValue) refused, state unchanged", d1, "WorldClock.Advance overflow guard");
            Check("WC-08", RefusedUnchanged(o, () => o.Advance(double.NaN), out string d2)
                    & RefusedUnchanged(o, () => o.Advance(double.PositiveInfinity), out string d3)
                    & RefusedUnchanged(o, () => o.Advance(-1d), out string d4),
                "refuse NaN, +Infinity and negative input, state unchanged", d2 + " " + d3 + " " + d4,
                "WorldClock.Advance input guard");
            Check("WC-09", RefusedUnchanged(o, () => o.TrySetRate(0f), out string d5)
                    & RefusedUnchanged(o, () => o.TrySetRate(float.NaN), out string d6)
                    & RefusedUnchanged(o, () => o.TrySetRate(WorldClock.MaxRate + 1f), out string d7),
                "refuse rate 0, NaN and above MaxRate, rate unchanged", d5 + " " + d6 + " " + d7,
                "WorldClock.IsValidRate");

            var h = new WorldClock(0, 0, WorldClock.MaxRate);
            bool reached = h.Advance(WorldClock.MaxTotalWorldSeconds / WorldClock.MaxRate);
            Check("WC-10", reached && h.TotalWorldSeconds == WorldClock.MaxTotalWorldSeconds && h.DaysElapsed == WorldClock.MaxWorldDays,
                "horizon: advancing exactly to MaxTotalWorldSeconds is allowed",
                $"advanced={reached} total={h.TotalWorldSeconds:R} day={h.DaysElapsed}", "WorldClock.Advance horizon check");
            Check("WC-11", RefusedUnchanged(h, () => h.Advance(0.001d), out string d8),
                "horizon: any further step past MaxTotalWorldSeconds refused, state unchanged", d8,
                "WorldClock.Advance overflow guard (step > MaxTotalWorldSeconds - TotalWorldSeconds)");

            var bad = new WorldClock(25, 61, -3f);
            Check("WC-12", bad.UsedFallbackStart && bad.UsedFallbackRate && bad.Hour == 7 && bad.Minute == 0 && bad.Rate == 12f,
                "invalid start/rate fall back to 07:00 at 12x",
                $"fallbackStart={bad.UsedFallbackStart} fallbackRate={bad.UsedFallbackRate} {bad.Hour:00}:{bad.Minute:00} rate={bad.Rate}",
                "WorldClock constructor");
        }

        private static bool RefusedUnchanged(WorldClock clock, Func<bool> action, out string detail)
        {
            double total = clock.TotalWorldSeconds;
            long days = clock.DaysElapsed;
            int minute = clock.MinuteOfDay;
            float rate = clock.Rate;
            bool accepted = action();
            bool unchanged = clock.TotalWorldSeconds.Equals(total) && clock.DaysElapsed == days
                && clock.MinuteOfDay == minute && clock.Rate.Equals(rate);
            detail = $"[accepted={accepted} total {total:R}->{clock.TotalWorldSeconds:R} day {days}->{clock.DaysElapsed} " +
                $"minute {minute}->{clock.MinuteOfDay} rate {rate}->{clock.Rate}]";
            return !accepted && unchanged;
        }

        // ---- PrototypeRoute trail attribution ---------------------------------------------------------------------

        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static MethodInfo trailAt;
        private static MethodInfo describeTrail;
        private static FieldInfo destinationField;

        private static void RouteChecks()
        {
            trailAt = typeof(PrototypeRoute).GetMethod("TrailAt", Instance, null, new[] { typeof(Vector3) }, null);
            describeTrail = typeof(PrototypeRoute).GetMethod("DescribeTrail", Static, null,
                new[] { typeof(PrototypeRoute.Trail), typeof(string) }, null);
            destinationField = typeof(PrototypeRoute).GetField("destination", Instance);
            if (trailAt == null || trailAt.ReturnType != typeof(PrototypeRoute.Trail) || describeTrail == null
                || destinationField == null || destinationField.FieldType != typeof(Bounds))
            {
                throw new SetupException("PrototypeRoute private members changed: expected Trail TrailAt(Vector3), " +
                    "static string DescribeTrail(Trail, string) and Bounds destination. Update PrototypeSmokeChecks " +
                    $"to the new names (found TrailAt={trailAt != null} DescribeTrail={describeTrail != null} " +
                    $"destination={destinationField != null}).");
            }

            Label("RT-01", PrototypeRoute.Trail.Direct, "Lối dốc");
            Label("RT-02", PrototypeRoute.Trail.Gentle, "Lối thoải");
            Label("RT-03", PrototypeRoute.Trail.Mixed, "Cả hai lối");

            const string overlapHint = "PrototypeRoute.TrailAt closest-centreline rule and TrailAmbiguityMeters (1 m)";
            const string gateHint = "PrototypeRoute.ClosestCorridorDistance 3.5 m height gate";
            const string sharedHint = "PrototypeRoute.TrailAt junction/destination early return";

            // Scenario A: two parallel, flat corridors 4 m apart (y = 10), half-width 3 m, so they overlap for x in [1, 3].
            // The lookout is far away until the lookout check sets it.
            WithRoute(route =>
            {
                route.SetTrailCorridors(Line(0f, 10f), Line(4f, 10f), 3f);
                SetDestination(route, new Vector3(200f, 0f, 200f));
                Expect("RT-04", route, new Vector3(0.5f, 10f, 20f), PrototypeRoute.Trail.Direct, "only the steep corridor", overlapHint);
                Expect("RT-05", route, new Vector3(1f, 10f, 20f), PrototypeRoute.Trail.Direct, "overlap, steep 1 m vs gentle 3 m", overlapHint);
                Expect("RT-06", route, new Vector3(3f, 10f, 20f), PrototypeRoute.Trail.Gentle, "overlap, gentle 1 m vs steep 3 m", overlapHint);
                Expect("RT-07", route, new Vector3(3.5f, 10f, 20f), PrototypeRoute.Trail.Gentle, "only the gentle corridor", overlapHint);
                Expect("RT-08", route, new Vector3(2f, 10f, 20f), PrototypeRoute.Trail.None, "overlap, equally close (2 m / 2 m) is neutral", overlapHint);
                Expect("RT-09", route, new Vector3(2.4f, 10f, 20f), PrototypeRoute.Trail.None, "overlap, within 1 m ambiguity (2.4 / 1.6) is neutral", overlapHint);
                Expect("RT-10", route, new Vector3(1.4f, 10f, 20f), PrototypeRoute.Trail.Direct, "overlap, just past ambiguity (1.4 / 2.6)", overlapHint);
                Expect("RT-11", route, new Vector3(-10f, 10f, 20f), PrototypeRoute.Trail.None, "outside both corridors", overlapHint);
                Expect("RT-12", route, new Vector3(0f, 13.5f, 20f), PrototypeRoute.Trail.Direct, "exactly 3.5 m above the steep centreline still counts", gateHint);
                Expect("RT-13", route, new Vector3(0f, 13.6f, 20f), PrototypeRoute.Trail.None, "3.6 m above the steep centreline does not count", gateHint);

                Expect("RT-14", route, new Vector3(1f, 10f, 5f), PrototypeRoute.Trail.Direct, "before a junction is set, overlap spot is steep", sharedHint);
                route.SetJunctionCheckpoint(new Vector3(2f, 10f, 5f), 1.5f, 2f);
                Expect("RT-15", route, new Vector3(1f, 10f, 5f), PrototypeRoute.Trail.None, "inside the shared junction area counts for neither", sharedHint);
                Expect("RT-16", route, new Vector3(1f, 10f, 9f), PrototypeRoute.Trail.Direct, "just outside the junction area is steep again", sharedHint);

                SetDestination(route, new Vector3(3f, 10f, 38f));
                Expect("RT-17", route, new Vector3(3f, 10f, 38f), PrototypeRoute.Trail.None, "inside the shared lookout area counts for neither", sharedHint);
                Expect("RT-18", route, new Vector3(3f, 10f, 34f), PrototypeRoute.Trail.Gentle, "just outside the lookout area is gentle again", sharedHint);
            });

            // Scenario B: stacked switchback, centrelines 1 m apart horizontally but 7 m apart vertically (y 10 and 17).
            // Without the height gate both would be about equally close (neutral); the gate picks the right layer.
            WithRoute(route =>
            {
                route.SetTrailCorridors(Line(0f, 10f), Line(1f, 17f), 3f);
                SetDestination(route, new Vector3(200f, 0f, 200f));
                Expect("RT-19", route, new Vector3(0.5f, 13.4f, 20f), PrototypeRoute.Trail.Direct, "stacked: lower layer within 3.5 m", gateHint);
                Expect("RT-20", route, new Vector3(0.5f, 13.6f, 20f), PrototypeRoute.Trail.Gentle, "stacked: upper layer within 3.5 m", gateHint);
            });

            // Scenario C: legacy box sections (MovementPrototype path, no corridors).
            WithRoute(route =>
            {
                route.SetTrailSections(new Bounds(new Vector3(0f, 10f, 20f), new Vector3(2f, 8f, 40f)),
                    new Bounds(new Vector3(10f, 10f, 20f), new Vector3(2f, 8f, 40f)));
                SetDestination(route, new Vector3(200f, 0f, 200f));
                const string legacyHint = "PrototypeRoute.TrailAt legacy SetTrailSections fallback";
                Expect("RT-21", route, new Vector3(0f, 10f, 20f), PrototypeRoute.Trail.Direct, "legacy: inside the steep box", legacyHint);
                Expect("RT-22", route, new Vector3(10f, 10f, 20f), PrototypeRoute.Trail.Gentle, "legacy: inside the gentle box", legacyHint);
                Expect("RT-23", route, new Vector3(5f, 10f, 20f), PrototypeRoute.Trail.None, "legacy: between the boxes", legacyHint);
                Expect("RT-24", route, new Vector3(0f, 20f, 20f), PrototypeRoute.Trail.None, "legacy: above the steep box", legacyHint);
            });
        }

        private static Vector3[] Line(float x, float y)
        {
            return new[] { new Vector3(x, y, 0f), new Vector3(x, y, 20f), new Vector3(x, y, 40f) };
        }

        private static void SetDestination(PrototypeRoute route, Vector3 center)
        {
            // Same shape as PrototypeRoute.CreateArrivalBounds with the scene defaults (half extent 1.2 m, height 0.8 m).
            destinationField.SetValue(route, new Bounds(center + Vector3.up * 0.2f, new Vector3(2.4f, 0.8f, 2.4f)));
        }

        private static void WithRoute(Action<PrototypeRoute> body)
        {
            GameObject go = EditorUtility.CreateGameObjectWithHideFlags("TrekkingSmokeRoute", HideFlags.HideAndDontSave);
            try
            {
                body(go.AddComponent<PrototypeRoute>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void Expect(string id, PrototypeRoute route, Vector3 position, PrototypeRoute.Trail expected,
            string what, string hint)
        {
            var got = (PrototypeRoute.Trail)trailAt.Invoke(route, new object[] { position });
            Check(id, got == expected, what, $"at {position} expected {expected} got {got}", hint);
        }

        private static void Label(string id, PrototypeRoute.Trail trail, string expected)
        {
            var got = (string)describeTrail.Invoke(null, new object[] { trail, "-" });
            Check(id, got == expected, $"label {trail} = \"{expected}\"", $"got \"{got}\"", "PrototypeRoute.DescribeTrail");
        }
    }
}
