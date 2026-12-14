using UnityEngine;

namespace StreetRacer
{
    /// <summary>Runtime entry point. The editor build workflow creates a scene containing only this component.</summary>
    public sealed class StreetRacerBootstrap : MonoBehaviour
    {
        private static StreetRacerBootstrap instance;
        private RoadCourse course;
        private RaceDirector raceDirector;
        private GameUI ui;
        private AudioDirector audioDirector;
        private CameraFollowRig cameraRig;
        private VehicleController previewCar;
        private Light sun;
        private ParticleSystem rain;
        private int previewVehicle;
        private int selectedTrack;
        private int modeIndex;
        private int upgradeIndex;
        private bool nightLighting = true;
        private bool rainEnabled = true;
        private bool settingsOpen;
        private bool lowSpecDevice;

        public int PreviewVehicle { get { return previewVehicle; } }
        public int SelectedTrack { get { return selectedTrack; } }
        public GameMode SelectedMode { get { return (GameMode)modeIndex; } }
        public UpgradeType SelectedUpgrade { get { return (UpgradeType)upgradeIndex; } }
        public RoadCourse Course { get { return course; } }
        public RaceDirector Race { get { return raceDirector; } }
        public GameUI UI { get { return ui; } }
        public bool IsNightLighting { get { return nightLighting; } }
        public bool IsRainEnabled { get { return rainEnabled; } }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            PlayerProfile.Load();
            Locale.Language = PlayerProfile.Language;
            Application.targetFrameRate = 60;
            Application.runInBackground = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            ApplyDeviceQuality();
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            selectedTrack = 0;
            previewVehicle = PlayerProfile.GetSelectedVehicle();
        }

        private void Start()
        {
            GameObject worldObject = new GameObject("Procedural Racing World");
            course = worldObject.AddComponent<RoadCourse>();
            course.Build(selectedTrack);

            CreateSun();
            CreateCamera();
            CreateRain();

            GameObject audioObject = new GameObject("Audio Director");
            audioDirector = audioObject.AddComponent<AudioDirector>();
            audioDirector.Initialize();

            GameObject directorObject = new GameObject("Race Director");
            raceDirector = directorObject.AddComponent<RaceDirector>();

            GameObject uiObject = new GameObject("STREET RACER UI");
            ui = uiObject.AddComponent<GameUI>();
            ui.Initialize(this);
            raceDirector.Configure(this, course, ui);

            ShowMenuPreview();
            ui.ShowMain();
            RefreshWorldSettings();
        }

        private void Update()
        {
            if (raceDirector != null && raceDirector.IsRacing)
                RaceControlInput.Tick();
            if (previewCar != null && previewCar.transform != null)
            {
                previewCar.transform.Rotate(Vector3.up, 10f * Time.unscaledDeltaTime, Space.World);
            }
            if (rain != null && cameraRig != null && cameraRig.transform != null)
            {
                Transform cameraTransform = Camera.main != null ? Camera.main.transform : transform;
                rain.transform.position = cameraTransform.position + Vector3.up * 35f;
            }
        }

        public void CycleMode(int direction)
        {
            modeIndex = (modeIndex + direction + ModeCatalog.Names.Length) % ModeCatalog.Names.Length;
            RefreshUI();
        }

        public void CycleTrack(int direction)
        {
            selectedTrack = (selectedTrack + direction + TrackCatalog.Names.Length) % TrackCatalog.Names.Length;
            course.Build(selectedTrack);
            RefreshWorldSettings();
            PlacePreviewCar();
            RefreshUI();
        }

        public void CycleVehicle(int direction)
        {
            previewVehicle = (previewVehicle + direction + VehicleCatalog.Names.Length) % VehicleCatalog.Names.Length;
            if (PlayerProfile.IsUnlocked(previewVehicle))
                PlayerProfile.SetSelectedVehicle(previewVehicle);
            ReplacePreviewCar();
            RefreshUI();
        }

        public bool SelectOrUnlockVehicle()
        {
            if (PlayerProfile.IsUnlocked(previewVehicle))
            {
                PlayerProfile.SetSelectedVehicle(previewVehicle);
                ReplacePreviewCar();
                RefreshUI();
                return true;
            }

            if (PlayerProfile.UnlockVehicle(previewVehicle))
            {
                PlayerProfile.SetSelectedVehicle(previewVehicle);
                ReplacePreviewCar();
                RefreshUI();
                ui.ShowToast("VEHICLE UNLOCKED");
                return true;
            }

            ui.ShowToast(Locale.T("not_enough_currency"));
            return false;
        }

        public void CycleUpgrade(int direction)
        {
            upgradeIndex = (upgradeIndex + direction + 6) % 6;
            RefreshUI();
        }

        public bool BuyUpgrade()
        {
            if (!PlayerProfile.IsUnlocked(previewVehicle))
            {
                ui.ShowToast("SELECT AN UNLOCKED VEHICLE FIRST");
                return false;
            }
            bool success = PlayerProfile.TryUpgrade(previewVehicle, SelectedUpgrade);
            if (success)
            {
                if (previewVehicle == PlayerProfile.GetSelectedVehicle())
                    ReplacePreviewCar();
                RefreshUI();
                ui.ShowToast("UPGRADE INSTALLED");
            }
            else
            {
                ui.ShowToast(Locale.T("not_enough_currency"));
            }
            return success;
        }

        public int GetSelectedVehicleUnlockCost()
        {
            return PlayerProfile.GetVehicleUnlockCost(previewVehicle);
        }

        public int GetSelectedUpgradeLevel()
        {
            return PlayerProfile.UpgradeLevel(previewVehicle, SelectedUpgrade);
        }

        public int GetSelectedUpgradeCost()
        {
            return PlayerProfile.GetUpgradeCost(SelectedUpgrade, GetSelectedUpgradeLevel());
        }

        public void StartSelectedRace()
        {
            if (!PlayerProfile.IsUnlocked(previewVehicle))
            {
                ui.ShowToast("UNLOCK THIS VEHICLE BEFORE RACING");
                return;
            }
            PlayerProfile.SetSelectedVehicle(previewVehicle);
            if (previewCar != null)
            {
                Destroy(previewCar.gameObject);
                previewCar = null;
            }
            settingsOpen = false;
            raceDirector.StartRace(SelectedMode, selectedTrack, previewVehicle);
        }

        public void PauseRace() { if (raceDirector != null) raceDirector.PauseRace(); }
        public void ResumeRace() { if (raceDirector != null) raceDirector.ResumeRace(); }
        public void RestartRace() { if (raceDirector != null) raceDirector.Restart(); }
        public void ReturnToMenu() { if (raceDirector != null) raceDirector.ReturnToMenu(); }

        public void ShowMenuPreview()
        {
            if (course == null) return;
            ReplacePreviewCar();
            if (audioDirector != null) audioDirector.SetActiveCar(null);
        }

        private void ReplacePreviewCar()
        {
            if (previewCar != null)
            {
                Destroy(previewCar.gameObject);
                previewCar = null;
            }
            if (course == null) return;

            float p = 0.14f;
            Vector3 forward = course.SampleForward(p);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            GameObject preview = new GameObject("Garage Display - " + VehicleCatalog.Names[previewVehicle]);
            preview.transform.SetPositionAndRotation(course.SamplePosition(p) + right * 1.2f + Vector3.up * 0.08f,
                Quaternion.LookRotation(forward, Vector3.up));
            previewCar = preview.AddComponent<VehicleController>();
            previewCar.Configure(previewVehicle, false);
            previewCar.enabled = false;
            Rigidbody body = preview.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
            WheelCollider[] wheels = preview.GetComponentsInChildren<WheelCollider>();
            for (int i = 0; i < wheels.Length; i++) wheels[i].enabled = false;
            SetCameraTarget(preview.transform, true);
        }

        private void PlacePreviewCar()
        {
            if (previewCar == null) return;
            float p = 0.14f;
            Vector3 forward = course.SampleForward(p);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            previewCar.transform.SetPositionAndRotation(course.SamplePosition(p) + right * 1.2f + Vector3.up * 0.08f,
                Quaternion.LookRotation(forward, Vector3.up));
        }

        public void SetCameraTarget(Transform target, bool preview)
        {
            if (cameraRig != null) cameraRig.SetTarget(target, preview);
        }

        public void SetActiveAudioCar(VehicleController car)
        {
            if (audioDirector != null) audioDirector.SetActiveCar(car);
        }

        public void PlayCollision(float impactSpeed)
        {
            if (audioDirector != null) audioDirector.PlayCollision(impactSpeed);
        }

        public void PlayUi()
        {
            if (audioDirector != null) audioDirector.PlayUi();
        }

        private void CreateSun()
        {
            GameObject sunObject = new GameObject("Cinematic Sun and Moon Light");
            sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.72f;
            sunObject.transform.rotation = Quaternion.Euler(36f, -32f, 0f);
            RefreshWorldSettings();
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 57f;
            camera.nearClipPlane = 0.12f;
            camera.farClipPlane = 800f;
            camera.allowHDR = !lowSpecDevice;
            camera.allowMSAA = true;
            cameraObject.AddComponent<AudioListener>();
            cameraRig = cameraObject.AddComponent<CameraFollowRig>();
            cameraRig.Configure(camera);
        }

        private void CreateRain()
        {
            GameObject rainObject = new GameObject("Localized Rainfall");
            rain = rainObject.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.loop = true;
            main.startLifetime = 1.7f;
            main.startSpeed = 18f;
            main.startSize = 0.045f;
            main.startColor = new Color(0.63f, 0.77f, 0.95f, 0.52f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200;
            var emission = rain.emission;
            emission.rateOverTime = 430f;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(155f, 0.1f, 155f);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0.5f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.1f);
            ParticleSystemRenderer renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.cameraVelocityScale = 0.03f;
            renderer.velocityScale = 0.08f;
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            RefreshRain();
        }

        public void ToggleRain()
        {
            rainEnabled = !rainEnabled;
            RefreshRain();
            RefreshUI();
        }

        public void ToggleLighting()
        {
            nightLighting = !nightLighting;
            RefreshWorldSettings();
            RefreshUI();
        }

        private void RefreshWorldSettings()
        {
            if (sun == null) return;
            if (nightLighting)
            {
                sun.intensity = 0.22f;
                sun.color = new Color(0.46f, 0.58f, 1f);
                sun.transform.rotation = Quaternion.Euler(8f, -35f, 0f);
            }
            else
            {
                sun.intensity = 1.15f;
                sun.color = new Color(1f, 0.81f, 0.62f);
                sun.transform.rotation = Quaternion.Euler(37f, -34f, 0f);
            }
            RenderSettings.ambientIntensity = nightLighting ? 0.48f : 0.95f;
            RefreshRain();
        }

        private void ApplyDeviceQuality()
        {
            int memory = SystemInfo.systemMemorySize;
            int graphicsMemory = SystemInfo.graphicsMemorySize;
            lowSpecDevice = (memory > 0 && memory <= 3500) || (graphicsMemory > 0 && graphicsMemory <= 512);
            QualitySettings.antiAliasing = lowSpecDevice ? 0 : 2;
            QualitySettings.shadows = lowSpecDevice ? ShadowQuality.Disable : ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = lowSpecDevice ? 32f : 75f;
            QualitySettings.pixelLightCount = lowSpecDevice ? 2 : 4;
            QualitySettings.lodBias = lowSpecDevice ? 0.75f : 1.15f;
            Application.targetFrameRate = lowSpecDevice ? 30 : 60;
        }

        private void RefreshRain()
        {
            if (rain == null) return;
            if (rainEnabled)
            {
                if (!rain.isPlaying) rain.Play();
            }
            else if (rain.isPlaying)
            {
                rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void ToggleSettings()
        {
            settingsOpen = !settingsOpen;
            if (settingsOpen) ui.ShowSettings();
            else ui.ShowMain();
        }

        public bool SettingsOpen { get { return settingsOpen; } }

        public void ToggleLanguage()
        {
            Locale.Language = Locale.IsPersian ? "en" : "fa";
            RefreshUI();
        }

        public void ToggleTilt()
        {
            PlayerProfile.TiltControls = !PlayerProfile.TiltControls;
            RefreshUI();
        }

        public void AdjustSensitivity(float delta)
        {
            PlayerProfile.ControlSensitivity += delta;
            RefreshUI();
        }

        public void AdjustVolume(float delta)
        {
            PlayerProfile.MasterVolume += delta;
            RefreshUI();
        }

        public void AdjustMusicVolume(float delta)
        {
            PlayerProfile.MusicVolume += delta;
            RefreshUI();
        }

        public void AdjustSfxVolume(float delta)
        {
            PlayerProfile.SfxVolume += delta;
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (ui != null) ui.RefreshMain();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PlayerProfile.Save();
        }

        private void OnApplicationQuit()
        {
            PlayerProfile.Save();
        }
    }

    /// <summary>Smoothed arcade chase camera shared by the garage and races.</summary>
    public sealed class CameraFollowRig : MonoBehaviour
    {
        private Camera targetCamera;
        private Transform target;
        private bool preview = true;
        private Vector3 velocity;

        public void Configure(Camera camera)
        {
            targetCamera = camera;
            transform.position = new Vector3(0f, 7f, -12f);
        }

        public void SetTarget(Transform followTarget, bool isPreview)
        {
            target = followTarget;
            preview = isPreview;
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float distance = preview ? 11.2f : 8.2f;
            float height = preview ? 4.4f : 3.6f;
            Vector3 desired = target.position - target.forward * distance + Vector3.up * height;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, preview ? 0.7f : 0.18f);
            Vector3 focus = target.position + target.forward * (preview ? 0.4f : 2.1f) + Vector3.up * 1.2f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus - transform.position, Vector3.up), Time.deltaTime * 6f);
            if (targetCamera != null)
            {
                VehicleController vehicle = target.GetComponent<VehicleController>();
                float speed = vehicle != null ? vehicle.SpeedKph : 0f;
                targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, (preview ? 56f : 58f) + speed * 0.022f, Time.deltaTime * 2f);
            }
        }
    }

    /// <summary>Dust/smoke plume when a racer uses the drift control at speed.</summary>
    public sealed class DriftParticleEffect : MonoBehaviour
    {
        private ParticleSystem smoke;
        private VehicleController vehicle;

        private void Awake()
        {
            vehicle = GetComponent<VehicleController>();
            GameObject effect = new GameObject("Rear Tire Smoke");
            effect.transform.SetParent(transform, false);
            effect.transform.localPosition = new Vector3(0f, 0.18f, -1.5f);
            smoke = effect.AddComponent<ParticleSystem>();
            var main = smoke.main;
            main.loop = true;
            main.startLifetime = 0.85f;
            main.startSpeed = 1.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.52f);
            main.startColor = new Color(0.60f, 0.67f, 0.76f, 0.40f);
            main.maxParticles = 90;
            var emission = smoke.emission;
            emission.rateOverTime = 0f;
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.32f;
            var renderer = smoke.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            smoke.Play();
        }

        private void Update()
        {
            if (smoke == null || vehicle == null || !vehicle.IsPlayer) return;
            var emission = smoke.emission;
            emission.rateOverTime = DriverInput.Drift && vehicle.SpeedKph > 38f ? 38f : 0f;
        }
    }
}
