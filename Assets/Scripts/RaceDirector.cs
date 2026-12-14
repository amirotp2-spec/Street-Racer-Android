using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetRacer
{
    public enum GameMode
    {
        QuickRace,
        TimeTrial,
        CircuitRace,
        TrafficChallenge,
        Career
    }

    public static class ModeCatalog
    {
        public static readonly string[] Names = { "Quick Race", "Time Trial", "Circuit Race", "Traffic Challenge", "Career" };

        public static string DisplayName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.TimeTrial: return Locale.T("time_trial");
                case GameMode.CircuitRace: return Locale.T("circuit");
                case GameMode.TrafficChallenge: return Locale.IsPersian ? "چالش ترافیک" : "Traffic Challenge";
                case GameMode.Career: return Locale.T("career");
                default: return Locale.T("quick_race");
            }
        }
    }

    public enum RaceControl
    {
        Left,
        Right,
        Throttle,
        Brake,
        Nitro,
        Drift
    }

    /// <summary>Combines hold-to-drive touch controls, optional tilt input, and keyboard controls.</summary>
    public static class RaceControlInput
    {
        private static readonly bool[] Touch = new bool[6];
        private static bool gyroActive;

        public static void SetTouch(RaceControl control, bool held)
        {
            Touch[(int)control] = held;
        }

        public static void Reset()
        {
            Array.Clear(Touch, 0, Touch.Length);
            DriverInput.Reset();
        }

        public static void Tick()
        {
            float touchSteer = (Touch[(int)RaceControl.Right] ? 1f : 0f) - (Touch[(int)RaceControl.Left] ? 1f : 0f);
            float keySteer = 0f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) keySteer -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) keySteer += 1f;

            float steer = Mathf.Clamp(touchSteer + keySteer, -1f, 1f);
            if (PlayerProfile.TiltControls)
            {
                try
                {
                    if (!gyroActive)
                    {
                        Input.gyro.enabled = true;
                        gyroActive = true;
                    }
                    steer = Mathf.Clamp(steer + Input.acceleration.x * 1.6f, -1f, 1f);
                }
                catch (Exception) { }
            }
            else if (gyroActive)
            {
                try { Input.gyro.enabled = false; } catch (Exception) { }
                gyroActive = false;
            }

            steer *= PlayerProfile.ControlSensitivity;
            DriverInput.Steering = Mathf.Clamp(steer, -1f, 1f);
            DriverInput.Throttle = (Touch[(int)RaceControl.Throttle] || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) ? 1f : 0f;
            DriverInput.Brake = (Touch[(int)RaceControl.Brake] || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) ? 1f : 0f;
            DriverInput.Nitro = Touch[(int)RaceControl.Nitro] || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            DriverInput.Drift = Touch[(int)RaceControl.Drift] || Input.GetKey(KeyCode.Space);
        }
    }

    public sealed class HoldControlButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public RaceControl Control;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            RaceControlInput.SetTouch(Control, true);
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
        {
            RaceControlInput.SetTouch(Control, false);
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
        {
            RaceControlInput.SetTouch(Control, false);
        }

        private void OnDisable()
        {
            RaceControlInput.SetTouch(Control, false);
        }
    }

    public sealed class RaceCarProgress : MonoBehaviour
    {
        public int NextCheckpoint;
        public int CompletedLaps;
        public bool CrossedStart;
        public bool Finished;
    }

    public sealed class CheckpointGate : MonoBehaviour
    {
        public RaceDirector Director;
        public int CheckpointIndex;

        private void OnTriggerEnter(Collider other)
        {
            if (Director == null) return;
            VehicleController vehicle = other.GetComponentInParent<VehicleController>();
            if (vehicle != null)
                Director.ProcessCheckpoint(vehicle, CheckpointIndex);
        }
    }

    /// <summary>Follow-the-racing-line opponent driver; gate triggers track its laps independently.</summary>
    public sealed class OpponentDriver : MonoBehaviour
    {
        public RoadCourse Course;
        public VehicleController Vehicle;
        public float SpeedBias = 1f;
        private float recoveryTimer;

        private void Update()
        {
            if (Course == null || Vehicle == null || !Vehicle.enabled) return;
            float progress = Course.ClosestProgress(transform.position);
            Vector3 target = Course.SamplePosition(progress + 0.020f);
            Vector3 localTarget = transform.InverseTransformPoint(target);
            float steer = Mathf.Clamp(localTarget.x / 8.5f, -1f, 1f);
            float turn = Mathf.Abs(steer);
            float throttle = turn > 0.85f ? 0.72f : 1f;
            float brake = turn > 0.96f ? 0.12f : 0f;
            bool drift = turn > 0.48f && Vehicle.SpeedKph > 86f;
            Vehicle.SetAIInput(steer, throttle, brake, drift, Vehicle.SpeedKph > 120f && turn < 0.35f);

            float distance = (transform.position - Course.SamplePosition(progress)).magnitude;
            recoveryTimer = distance > 24f ? recoveryTimer + Time.deltaTime : 0f;
            if (recoveryTimer > 2.0f)
            {
                Vector3 forward = Course.SampleForward(progress);
                transform.SetPositionAndRotation(Course.SamplePosition(progress) + Vector3.up * 0.45f,
                    Quaternion.LookRotation(forward, Vector3.up));
                Rigidbody body = GetComponent<Rigidbody>();
                if (body != null) body.velocity = Vector3.zero;
                recoveryTimer = 0f;
            }
        }
    }

    /// <summary>Lightweight kinematic traffic cars that follow the course and collide with racers.</summary>
    public sealed class TrafficDriver : MonoBehaviour
    {
        public RoadCourse Course;
        public float Progress;
        public float SpeedMetresPerSecond = 12f;
        public float LaneOffset = -2.5f;

        private void Update()
        {
            if (Course == null) return;
            Progress = Mathf.Repeat(Progress + SpeedMetresPerSecond * Time.deltaTime / 590f, 1f);
            Vector3 forward = Course.SampleForward(Progress);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            transform.SetPositionAndRotation(Course.SamplePosition(Progress) + right * LaneOffset + Vector3.up * 0.04f,
                Quaternion.LookRotation(forward, Vector3.up));
        }

        private void OnDestroy()
        {
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                if (Application.isPlaying) Destroy(renderer.sharedMaterial);
                else DestroyImmediate(renderer.sharedMaterial);
            }
        }
    }

    public sealed class CollisionSoundRelay : MonoBehaviour
    {
        public StreetRacerBootstrap Owner;

        private void OnCollisionEnter(Collision collision)
        {
            if (Owner != null && collision != null)
                Owner.PlayCollision(collision.relativeVelocity.magnitude);
        }
    }

    /// <summary>Owns race state, checkpoints, opponents, rewards, and result evaluation.</summary>
    public sealed class RaceDirector : MonoBehaviour
    {
        private enum State { Menu, Countdown, Racing, Paused, Results }

        private sealed class CheckpointState
        {
            public int next;
            public int laps;
            public bool crossedStart;
            public bool finished;
        }

        private const int CheckpointCount = 6;
        private const float RaceTimeLimit = 240f;
        private StreetRacerBootstrap owner;
        private RoadCourse course;
        private GameUI ui;
        private VehicleController player;
        private readonly List<VehicleController> opponents = new List<VehicleController>();
        private readonly List<GameObject> trafficCars = new List<GameObject>();
        private readonly List<GameObject> gates = new List<GameObject>();
        private readonly Dictionary<VehicleController, CheckpointState> carStates = new Dictionary<VehicleController, CheckpointState>();
        private State state = State.Menu;
        private float countdown;
        private float raceTime;
        private int targetLaps = 2;
        private GameMode currentMode;
        private int targetTrack;

        public VehicleController PlayerCar { get { return player; } }
        public int RacerCount { get { return opponents.Count + 1; } }
        public bool IsRacing { get { return state == State.Racing || state == State.Countdown; } }
        public GameMode CurrentMode { get { return currentMode; } }
        public float RaceTime { get { return raceTime; } }

        public void Configure(StreetRacerBootstrap bootstrap, RoadCourse roadCourse, GameUI gameUI)
        {
            owner = bootstrap;
            course = roadCourse;
            ui = gameUI;
        }

        public void StartRace(GameMode mode, int trackIndex, int vehicleIndex)
        {
            Time.timeScale = 1f;
            CleanupRaceObjects();
            RaceControlInput.Reset();
            currentMode = mode;
            targetTrack = trackIndex;
            targetLaps = mode == GameMode.TimeTrial ? 1 : mode == GameMode.CircuitRace ? 3 : 2;
            raceTime = 0f;
            state = State.Countdown;
            countdown = 3.15f;
            carStates.Clear();

            course.Build(trackIndex);
            CreateCheckpointGates();
            CreatePlayer(vehicleIndex);
            if (mode != GameMode.TimeTrial)
                CreateOpponents(mode == GameMode.TrafficChallenge ? 2 : 3);
            CreateTraffic(mode == GameMode.TrafficChallenge ? 8 : 4);
            owner.SetActiveAudioCar(player);
            owner.SetCameraTarget(player.transform, false);
            ui.ShowRace();
            ui.SetCountdown("3");
        }

        private void CreateCheckpointGates()
        {
            for (int i = 0; i < CheckpointCount; i++)
            {
                float progress = (float)i / CheckpointCount;
                Vector3 forward = course.SampleForward(progress);
                GameObject gate = new GameObject("Checkpoint " + (i + 1));
                gate.transform.SetParent(transform, false);
                gate.transform.SetPositionAndRotation(course.SamplePosition(progress) + Vector3.up * 1.2f,
                    Quaternion.LookRotation(forward, Vector3.up));
                BoxCollider trigger = gate.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(RoadCourse.RoadWidth, 3f, 1.1f);
                CheckpointGate checkpoint = gate.AddComponent<CheckpointGate>();
                checkpoint.Director = this;
                checkpoint.CheckpointIndex = i;
                gates.Add(gate);
            }
        }

        private void CreatePlayer(int vehicleIndex)
        {
            float startProgress = 0.986f;
            Vector3 forward = course.SampleForward(startProgress);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 position = course.SamplePosition(startProgress) + right * 1.7f + Vector3.up * 0.08f;
            GameObject car = new GameObject("Player Racer - " + VehicleCatalog.Names[vehicleIndex]);
            car.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            player = car.AddComponent<VehicleController>();
            player.Configure(vehicleIndex, true);
            player.SetControlEnabled(false);
            car.AddComponent<DriftParticleEffect>();
            CollisionSoundRelay impactAudio = car.AddComponent<CollisionSoundRelay>();
            impactAudio.Owner = owner;
            AddProgress(player);
            owner.SetCameraTarget(player.transform, false);
        }

        private void CreateOpponents(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float startProgress = 0.975f - i * 0.0025f;
                Vector3 forward = course.SampleForward(startProgress);
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                float lane = i % 2 == 0 ? -2.1f : 2.1f;
                Vector3 position = course.SamplePosition(startProgress) + right * lane + Vector3.up * 0.08f;
                int vehicleIndex = (i * 2 + 2) % VehicleCatalog.Names.Length;
                GameObject car = new GameObject("Rival " + (i + 1) + " - " + VehicleCatalog.Names[vehicleIndex]);
                car.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
                VehicleController controller = car.AddComponent<VehicleController>();
                controller.Configure(vehicleIndex, false);
                controller.SetControlEnabled(false);
                OpponentDriver ai = car.AddComponent<OpponentDriver>();
                ai.Course = course;
                ai.Vehicle = controller;
                ai.SpeedBias = 0.95f + i * 0.05f;
                AddProgress(controller);
                opponents.Add(controller);
            }
        }

        private void AddProgress(VehicleController vehicle)
        {
            carStates[vehicle] = new CheckpointState();
            RaceCarProgress marker = vehicle.gameObject.AddComponent<RaceCarProgress>();
            marker.NextCheckpoint = 0;
            marker.CompletedLaps = 0;
        }

        private void CreateTraffic(int count)
        {
            uint seed = (uint)(targetTrack * 109 + (int)currentMode * 887 + 104729);
            for (int i = 0; i < count; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float progress = (i + 1f) / (count + 2f) + (seed % 1000) / 5000f;
                float lane = (i % 2 == 0) ? -3.1f : 3.1f;
                float speed = (currentMode == GameMode.TrafficChallenge ? 10f : 13f) + (seed % 900) / 100f;
                GameObject car = new GameObject("Traffic Car " + (i + 1));
                car.transform.SetParent(transform, false);
                car.transform.localScale = new Vector3(1.55f, 1.08f, 3.4f);
                BoxCollider collider = car.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, 0.56f, 0f);
                collider.size = new Vector3(1f, 0.86f, 1f);
                Rigidbody body = car.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                MeshRenderer renderer = car.AddComponent<MeshRenderer>();
                MeshFilter filter = car.AddComponent<MeshFilter>();
                Mesh cube = CreateTrafficBodyMesh();
                filter.sharedMesh = cube;
                Material material = new Material(Shader.Find("Standard"));
                material.color = new Color(0.18f + (i % 3) * 0.16f, 0.24f + (i % 2) * 0.18f, 0.32f + (i % 4) * 0.1f);
                renderer.sharedMaterial = material;
                TrafficDriver driver = car.AddComponent<TrafficDriver>();
                driver.Course = course;
                driver.Progress = Mathf.Repeat(progress, 1f);
                driver.SpeedMetresPerSecond = speed;
                driver.LaneOffset = lane;
                trafficCars.Add(car);
            }
        }

        private Mesh CreateTrafficBodyMesh()
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            mesh.name = "Traffic Car Body Shared";
            Destroy(temp);
            return mesh;
        }

        public void ProcessCheckpoint(VehicleController vehicle, int checkpointIndex)
        {
            if (state != State.Racing || vehicle == null) return;
            CheckpointState progress;
            if (!carStates.TryGetValue(vehicle, out progress) || progress.finished || checkpointIndex != progress.next)
                return;

            if (checkpointIndex == 0)
            {
                if (progress.crossedStart)
                {
                    progress.laps++;
                    RaceCarProgress marker = vehicle.GetComponent<RaceCarProgress>();
                    if (marker != null) marker.CompletedLaps = progress.laps;
                    if (progress.laps >= targetLaps)
                    {
                        progress.finished = true;
                        if (vehicle == player)
                        {
                            int position = CalculatePosition();
                            Finish(currentMode == GameMode.TimeTrial || position == 1, position);
                        }
                    }
                }
                else
                {
                    progress.crossedStart = true;
                    RaceCarProgress marker = vehicle.GetComponent<RaceCarProgress>();
                    if (marker != null) marker.CrossedStart = true;
                }
                progress.next = 1;
            }
            else
            {
                progress.next = checkpointIndex + 1;
                if (progress.next >= CheckpointCount) progress.next = 0;
            }
            RaceCarProgress updateMarker = vehicle.GetComponent<RaceCarProgress>();
            if (updateMarker != null) updateMarker.NextCheckpoint = progress.next;
        }

        private void Update()
        {
            if (state == State.Countdown)
            {
                countdown -= Time.deltaTime;
                if (countdown > 0f)
                {
                    ui.SetCountdown(Mathf.CeilToInt(countdown).ToString());
                }
                else
                {
                    state = State.Racing;
                    ui.SetCountdown("GO!");
                    if (player != null) player.SetControlEnabled(true);
                    for (int i = 0; i < opponents.Count; i++)
                        if (opponents[i] != null) opponents[i].SetControlEnabled(true);
                    Invoke("ClearCountdown", 1.0f);
                }
            }
            else if (state == State.Racing)
            {
                raceTime += Time.deltaTime;
                if (raceTime >= RaceTimeLimit)
                {
                    Finish(false, CalculatePosition());
                    return;
                }
                RaceCarProgress playerProgress = player != null ? player.GetComponent<RaceCarProgress>() : null;
                int lap = playerProgress != null ? Mathf.Min(playerProgress.CompletedLaps + (playerProgress.CrossedStart ? 1 : 0), targetLaps) : 0;
                ui.RefreshRace(raceTime, lap, targetLaps, CalculatePosition(), player != null ? player.SpeedKph : 0f);
            }
        }

        private void ClearCountdown()
        {
            if (state == State.Racing && ui != null) ui.SetCountdown(string.Empty);
        }

        private int CalculatePosition()
        {
            if (player == null) return opponents.Count + 1;
            int playerScore = GetProgressScore(player);
            int position = 1;
            for (int i = 0; i < opponents.Count; i++)
            {
                if (opponents[i] != null && GetProgressScore(opponents[i]) > playerScore)
                    position++;
            }
            return position;
        }

        private int GetProgressScore(VehicleController vehicle)
        {
            CheckpointState p;
            if (vehicle == null || !carStates.TryGetValue(vehicle, out p)) return 0;
            return p.laps * CheckpointCount + p.next + (p.finished ? 1 : 0);
        }

        public void PauseRace()
        {
            if (state != State.Racing) return;
            state = State.Paused;
            Time.timeScale = 0f;
            RaceControlInput.Reset();
            ui.ShowPause();
        }

        public void ResumeRace()
        {
            if (state != State.Paused) return;
            Time.timeScale = 1f;
            state = State.Racing;
            ui.ShowRace();
        }

        private void Finish(bool won, int position)
        {
            if (state == State.Results) return;
            state = State.Results;
            RaceControlInput.Reset();
            if (player != null) player.SetControlEnabled(false);
            for (int i = 0; i < opponents.Count; i++)
                if (opponents[i] != null) opponents[i].SetControlEnabled(false);

            int reward = Mathf.Max(250, 450 + (won ? 850 : 0) + (opponents.Count + 1 - position) * 200 + Mathf.Max(0, 30 - Mathf.RoundToInt(raceTime / 8f)) * 10);
            PlayerProfile.Award(reward);
            PlayerProfile.AddRaceCompletion();
            PlayerProfile.SetBestTime(currentMode.ToString() + "_" + targetTrack, raceTime);
            string outcome = Locale.IsPersian ? (won ? "پیروزی" : "پایان مسابقه") : (won ? "VICTORY" : "RACE FINISHED");
            string details = outcome + "\n" + position + " / " + (opponents.Count + 1) + "   •   " + raceTime.ToString("0.00") + "s";
            ui.ShowResults(won, details, reward, raceTime, position);
        }

        public void Restart()
        {
            StartRace(currentMode, targetTrack, PlayerProfile.GetSelectedVehicle());
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            state = State.Menu;
            RaceControlInput.Reset();
            CleanupRaceObjects();
            carStates.Clear();
            owner.SetActiveAudioCar(null);
            ui.ShowMain();
            owner.ShowMenuPreview();
        }

        private void CleanupRaceObjects()
        {
            if (player != null)
            {
                Destroy(player.gameObject);
                player = null;
            }
            for (int i = 0; i < opponents.Count; i++)
                if (opponents[i] != null) Destroy(opponents[i].gameObject);
            opponents.Clear();
            for (int i = 0; i < trafficCars.Count; i++)
                if (trafficCars[i] != null) Destroy(trafficCars[i]);
            trafficCars.Clear();
            for (int i = 0; i < gates.Count; i++)
                if (gates[i] != null) Destroy(gates[i]);
            gates.Clear();
        }
    }
}
