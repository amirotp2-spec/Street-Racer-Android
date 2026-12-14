using UnityEngine;

namespace StreetRacer
{
    /// <summary>Base performance and paint definitions for the eight street cars.</summary>
    public static class VehicleCatalog
    {
        public static readonly string[] Names =
        {
            "Metro GT", "Rally Fox", "Vortex S", "Nightline", "Canyon XR", "Apex RS", "Titan Street", "Neon Comet"
        };

        private static readonly float[] SpeedValues = { 188f, 202f, 224f, 238f, 214f, 252f, 232f, 270f };
        private static readonly float[] AccelerationValues = { 8.2f, 9.0f, 9.7f, 10.1f, 9.4f, 10.8f, 9.8f, 11.4f };
        private static readonly float[] SteeringValues = { 30f, 34f, 31f, 29f, 35f, 32f, 27f, 33f };
        private static readonly Color[] PaintColors =
        {
            new Color(0.12f, 0.56f, 0.82f), new Color(0.92f, 0.29f, 0.11f),
            new Color(0.72f, 0.13f, 0.20f), new Color(0.20f, 0.22f, 0.29f),
            new Color(0.82f, 0.58f, 0.16f), new Color(0.12f, 0.66f, 0.53f),
            new Color(0.55f, 0.57f, 0.61f), new Color(0.46f, 0.23f, 0.77f)
        };

        public static float BaseSpeedKph(int index) { return SpeedValues[ClampIndex(index)]; }
        public static float BaseAcceleration(int index) { return AccelerationValues[ClampIndex(index)]; }
        public static float BaseSteering(int index) { return SteeringValues[ClampIndex(index)]; }
        public static Color BodyColor(int index) { return PaintColors[ClampIndex(index)]; }

        private static int ClampIndex(int index) { return Mathf.Clamp(index, 0, Names.Length - 1); }
    }

    /// <summary>Simple shared input state for the local player vehicle.</summary>
    public static class DriverInput
    {
        public static float Steering;
        public static float Throttle;
        public static float Brake;
        public static bool Nitro;
        public static bool Drift;

        public static void Reset()
        {
            Steering = 0f;
            Throttle = 0f;
            Brake = 0f;
            Nitro = false;
            Drift = false;
        }
    }

    /// <summary>
    /// Self-contained arcade vehicle. Add this component to an empty GameObject, then call Configure.
    /// Local +Z is forward; all visuals and wheel colliders are generated at configuration time.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour
    {
        private const int WheelCount = 4;
        private const float KphPerMetrePerSecond = 3.6f;
        private const float DriftGripMultiplier = 0.58f;

        private sealed class VehicleShape
        {
            public float length;
            public float width;
            public float bodyHeight;
            public float roofWidth;
            public float roofLength;
            public float roofHeight;
            public float cabinOffset;
            public float wheelRadius;
            public float wingHeight;
            public bool hasWing;
            public bool rallyLights;
        }

        private static readonly VehicleShape[] Shapes =
        {
            new VehicleShape { length = 4.15f, width = 1.76f, bodyHeight = 0.52f, roofWidth = 1.43f, roofLength = 1.72f, roofHeight = 0.48f, cabinOffset = -0.02f, wheelRadius = 0.36f },
            new VehicleShape { length = 4.05f, width = 1.80f, bodyHeight = 0.50f, roofWidth = 1.42f, roofLength = 1.60f, roofHeight = 0.52f, cabinOffset = -0.16f, wheelRadius = 0.38f, rallyLights = true },
            new VehicleShape { length = 4.28f, width = 1.83f, bodyHeight = 0.48f, roofWidth = 1.42f, roofLength = 1.54f, roofHeight = 0.43f, cabinOffset = -0.22f, wheelRadius = 0.37f, hasWing = true, wingHeight = 0.96f },
            new VehicleShape { length = 4.50f, width = 1.88f, bodyHeight = 0.55f, roofWidth = 1.50f, roofLength = 1.86f, roofHeight = 0.50f, cabinOffset = 0.06f, wheelRadius = 0.39f },
            new VehicleShape { length = 4.35f, width = 1.90f, bodyHeight = 0.58f, roofWidth = 1.50f, roofLength = 1.68f, roofHeight = 0.53f, cabinOffset = -0.10f, wheelRadius = 0.41f, rallyLights = true },
            new VehicleShape { length = 4.32f, width = 1.86f, bodyHeight = 0.46f, roofWidth = 1.43f, roofLength = 1.45f, roofHeight = 0.41f, cabinOffset = -0.25f, wheelRadius = 0.38f, hasWing = true, wingHeight = 1.00f },
            new VehicleShape { length = 4.65f, width = 1.96f, bodyHeight = 0.63f, roofWidth = 1.62f, roofLength = 1.98f, roofHeight = 0.55f, cabinOffset = 0.09f, wheelRadius = 0.43f, hasWing = true, wingHeight = 1.14f },
            new VehicleShape { length = 4.18f, width = 1.84f, bodyHeight = 0.47f, roofWidth = 1.40f, roofLength = 1.50f, roofHeight = 0.40f, cabinOffset = -0.18f, wheelRadius = 0.37f, hasWing = true, wingHeight = 0.94f }
        };

        [SerializeField] private float maxSpeedKph;
        [SerializeField] private float speedKph;

        private Rigidbody body;
        private WheelCollider[] wheelColliders;
        private Transform[] wheelVisuals;
        private Transform generatedVisuals;
        private GameObject[] wheelColliderObjects;
        private Material bodyMaterial;
        private Material glassMaterial;
        private Material rubberMaterial;
        private Material metalMaterial;
        private Material headlightMaterial;
        private Material tailLightMaterial;
        private Material accentMaterial;
        private int vehicleIndex;
        private float acceleration;
        private float steeringDegrees;
        private float brakeFactor = 1f;
        private float gripFactor = 1f;
        private float nitroFactor = 1f;
        private float normalSidewaysStiffness = 1f;
        private float driftSidewaysStiffness = 1f;
        private bool isPlayer;
        private bool configured;
        private bool controlsEnabled = true;
        private bool currentDrift;
        private float aiSteer;
        private float aiThrottle;
        private float aiBrake;
        private bool aiDrift;
        private bool aiNitro;

        public int VehicleIndex { get { return vehicleIndex; } private set { vehicleIndex = value; } }
        public float SpeedKph { get { return speedKph; } }
        public float MaxSpeedKph { get { return maxSpeedKph; } }
        public bool IsPlayer { get { return isPlayer; } private set { isPlayer = value; } }

        /// <summary>Build the selected vehicle and apply its saved upgrades.</summary>
        public void Configure(int vehicleIndex, bool isPlayer)
        {
            this.VehicleIndex = Mathf.Clamp(vehicleIndex, 0, VehicleCatalog.Names.Length - 1);
            this.IsPlayer = isPlayer;
            this.maxSpeedKph = VehicleCatalog.BaseSpeedKph(this.VehicleIndex);
            this.acceleration = VehicleCatalog.BaseAcceleration(this.VehicleIndex);
            this.steeringDegrees = VehicleCatalog.BaseSteering(this.VehicleIndex);
            this.brakeFactor = 1f;
            this.gripFactor = 1f;
            this.nitroFactor = 1f;

            if (isPlayer)
            {
                maxSpeedKph *= PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Engine);
                maxSpeedKph *= PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Turbo);
                acceleration *= PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Engine);
                acceleration *= PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Turbo);
                brakeFactor = PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Brakes);
                gripFactor = PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Tires) *
                             PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Handling);
                steeringDegrees *= PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Handling);
                nitroFactor = PlayerProfile.GetUpgradeEffectFactor(this.VehicleIndex, UpgradeType.Nitro);
            }

            body = GetComponent<Rigidbody>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody>();
            body.mass = 1250f + this.VehicleIndex * 28f;
            body.drag = 0.025f;
            body.angularDrag = 0.55f;
            body.centerOfMass = new Vector3(0f, -0.28f, 0f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            BoxCollider chassis = GetComponent<BoxCollider>();
            if (chassis == null)
                chassis = gameObject.AddComponent<BoxCollider>();
            VehicleShape shape = Shapes[this.VehicleIndex];
            chassis.center = new Vector3(0f, 0.58f, 0f);
            chassis.size = new Vector3(shape.width, shape.bodyHeight + 0.30f, shape.length);

            RemoveGeneratedParts();
            DestroyMaterials();
            CreateMaterials(VehicleCatalog.BodyColor(this.VehicleIndex));
            generatedVisuals = new GameObject("Generated Vehicle Visuals").transform;
            generatedVisuals.SetParent(transform, false);
            BuildVisuals(shape, VehicleCatalog.BodyColor(this.VehicleIndex));
            normalSidewaysStiffness = 1.05f * gripFactor;
            driftSidewaysStiffness = normalSidewaysStiffness * DriftGripMultiplier;
            CreateWheels(shape);
            currentDrift = false;
            aiSteer = aiThrottle = aiBrake = 0f;
            aiDrift = aiNitro = false;
            speedKph = 0f;
            controlsEnabled = true;
            configured = true;
        }

        /// <summary>Allow or suppress player/AI driving input without disabling vehicle physics.</summary>
        public void SetControlEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            if (!enabled)
            {
                aiSteer = aiThrottle = aiBrake = 0f;
                aiDrift = aiNitro = false;
            }
        }

        /// <summary>Set the AI's current normalized controls. Used only when this is not the player car.</summary>
        public void SetAIInput(float steer, float throttle, float brake, bool drift, bool nitro)
        {
            aiSteer = Mathf.Clamp(steer, -1f, 1f);
            aiThrottle = Mathf.Clamp(throttle, -1f, 1f);
            aiBrake = Mathf.Clamp01(brake);
            aiDrift = drift;
            aiNitro = nitro;
        }

        private void FixedUpdate()
        {
            if (!configured || body == null || wheelColliders == null)
                return;

            float steer;
            float throttle;
            float brake;
            bool drift;
            bool nitro;
            if (!controlsEnabled)
            {
                steer = throttle = brake = 0f;
                drift = nitro = false;
            }
            else if (IsPlayer)
            {
                steer = Mathf.Clamp(DriverInput.Steering, -1f, 1f);
                throttle = Mathf.Clamp(DriverInput.Throttle, -1f, 1f);
                brake = Mathf.Clamp01(DriverInput.Brake);
                drift = DriverInput.Drift;
                nitro = DriverInput.Nitro;
            }
            else
            {
                steer = aiSteer;
                throttle = aiThrottle;
                brake = aiBrake;
                drift = aiDrift;
                nitro = aiNitro;
            }

            speedKph = body.velocity.magnitude * KphPerMetrePerSecond;
            float forwardSpeed = Vector3.Dot(body.velocity, transform.forward) * KphPerMetrePerSecond;
            float steeringScale = Mathf.Clamp01(1f - Mathf.Max(0f, speedKph - 100f) / 260f);
            float steerAngle = steer * steeringDegrees * (0.38f + 0.62f * steeringScale);
            wheelColliders[0].steerAngle = steerAngle;
            wheelColliders[1].steerAngle = steerAngle;
            wheelColliders[2].steerAngle = 0f;
            wheelColliders[3].steerAngle = 0f;

            if (drift != currentDrift)
            {
                currentDrift = drift;
                ApplyGrip(currentDrift ? driftSidewaysStiffness : normalSidewaysStiffness);
            }

            float effectiveMaximum = maxSpeedKph * (nitro ? 1.14f : 1f);
            float torque = 0f;
            float brakeTorque = brake * (2900f * brakeFactor);
            if (throttle > 0f && forwardSpeed < effectiveMaximum)
            {
                torque = acceleration * body.mass * wheelColliders[2].radius * 0.5f * throttle;
            }
            else if (throttle < 0f && forwardSpeed > -maxSpeedKph * 0.34f)
            {
                torque = acceleration * body.mass * wheelColliders[2].radius * 0.5f * throttle * 0.58f;
            }

            if (nitro && throttle > 0f && forwardSpeed < effectiveMaximum)
                torque *= 1.28f * nitroFactor;

            if (drift && brake > 0.15f)
            {
                wheelColliders[2].brakeTorque = brakeTorque * 0.22f;
                wheelColliders[3].brakeTorque = brakeTorque * 0.22f;
            }
            else
            {
                wheelColliders[2].brakeTorque = brakeTorque;
                wheelColliders[3].brakeTorque = brakeTorque;
            }
            wheelColliders[0].brakeTorque = brakeTorque;
            wheelColliders[1].brakeTorque = brakeTorque;

            bool withinSpeedLimit = (throttle >= 0f && forwardSpeed < effectiveMaximum) ||
                                    (throttle < 0f && forwardSpeed > -maxSpeedKph * 0.34f);
            float driveTorque = withinSpeedLimit ? torque : 0f;
            wheelColliders[2].motorTorque = driveTorque;
            wheelColliders[3].motorTorque = driveTorque;

            ApplyAntiRoll(0, 1, 7500f);
            ApplyAntiRoll(2, 3, 6500f);
            UpdateWheelVisuals();
        }

        private void ApplyGrip(float stiffness)
        {
            if (wheelColliders == null)
                return;
            for (int i = 0; i < wheelColliders.Length; i++)
            {
                if (wheelColliders[i] == null)
                    continue;
                WheelFrictionCurve sideways = wheelColliders[i].sidewaysFriction;
                sideways.stiffness = stiffness;
                wheelColliders[i].sidewaysFriction = sideways;
            }
        }

        private void ApplyAntiRoll(int leftWheel, int rightWheel, float antiRoll)
        {
            WheelCollider left = wheelColliders[leftWheel];
            WheelCollider right = wheelColliders[rightWheel];
            WheelHit hit;
            float leftTravel = 1f;
            float rightTravel = 1f;
            bool leftGrounded = left.GetGroundHit(out hit);
            if (leftGrounded)
                leftTravel = (-left.transform.InverseTransformPoint(hit.point).y - left.radius) / left.suspensionDistance;
            bool rightGrounded = right.GetGroundHit(out hit);
            if (rightGrounded)
                rightTravel = (-right.transform.InverseTransformPoint(hit.point).y - right.radius) / right.suspensionDistance;

            float force = (leftTravel - rightTravel) * antiRoll;
            if (leftGrounded)
                body.AddForceAtPosition(left.transform.up * -force, left.transform.position);
            if (rightGrounded)
                body.AddForceAtPosition(right.transform.up * force, right.transform.position);
        }

        private void UpdateWheelVisuals()
        {
            for (int i = 0; i < WheelCount; i++)
            {
                if (wheelColliders[i] == null || wheelVisuals[i] == null)
                    continue;
                Vector3 position;
                Quaternion rotation;
                wheelColliders[i].GetWorldPose(out position, out rotation);
                wheelVisuals[i].SetPositionAndRotation(position, rotation);
            }
        }

        private void CreateWheels(VehicleShape shape)
        {
            wheelColliders = new WheelCollider[WheelCount];
            wheelVisuals = new Transform[WheelCount];
            wheelColliderObjects = new GameObject[WheelCount];
            float halfTrack = shape.width * 0.39f;
            float frontZ = shape.length * 0.31f;
            float rearZ = -shape.length * 0.31f;
            for (int i = 0; i < WheelCount; i++)
            {
                bool front = i < 2;
                float side = (i % 2 == 0) ? -1f : 1f;
                Vector3 localPosition = new Vector3(side * halfTrack, shape.wheelRadius + 0.12f, front ? frontZ : rearZ);

                GameObject colliderObject = new GameObject(front ? "Front Wheel Collider" : "Rear Wheel Collider");
                colliderObject.layer = gameObject.layer;
                colliderObject.transform.SetParent(transform, false);
                colliderObject.transform.localPosition = localPosition;
                colliderObject.transform.localRotation = Quaternion.identity;
                WheelCollider wheel = colliderObject.AddComponent<WheelCollider>();
                wheel.radius = shape.wheelRadius;
                wheel.mass = 24f;
                wheel.wheelDampingRate = 1.1f;
                wheel.suspensionDistance = 0.20f;
                JointSpring spring = wheel.suspensionSpring;
                spring.spring = 33000f;
                spring.damper = 4300f;
                spring.targetPosition = 0.52f;
                wheel.suspensionSpring = spring;
                WheelFrictionCurve forward = wheel.forwardFriction;
                forward.stiffness = 1.15f;
                wheel.forwardFriction = forward;
                WheelFrictionCurve sideways = wheel.sidewaysFriction;
                sideways.stiffness = normalSidewaysStiffness;
                wheel.sidewaysFriction = sideways;

                wheelColliders[i] = wheel;
                wheelColliderObjects[i] = colliderObject;
                wheelVisuals[i] = BuildWheelVisual(shape, side);
                wheelVisuals[i].localPosition = localPosition;
            }
        }

        private Transform BuildWheelVisual(VehicleShape shape, float side)
        {
            GameObject wheelRoot = new GameObject("Wheel Visual");
            wheelRoot.layer = gameObject.layer;
            Transform root = wheelRoot.transform;
            root.SetParent(transform, false);
            float diameter = shape.wheelRadius * 2f;
            GameObject tire = CreatePrimitive("Low-Poly Tire", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, 0f), new Vector3(0.25f, diameter, diameter), Quaternion.Euler(0f, 0f, 90f), rubberMaterial);
            tire.layer = gameObject.layer;
            CreatePrimitive("Wheel Hub", PrimitiveType.Cylinder, root,
                new Vector3(side * 0.105f, 0f, 0f), new Vector3(0.07f, diameter * 0.52f, diameter * 0.52f), Quaternion.Euler(0f, 0f, 90f), metalMaterial).layer = gameObject.layer;
            return root;
        }

        private void BuildVisuals(VehicleShape shape, Color paint)
        {
            float y = 0.58f;
            float halfWidth = shape.width * 0.5f;
            CreatePrimitive("Sculpted Lower Chassis", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, y - shape.bodyHeight * 0.16f, 0f), new Vector3(shape.width, 0.31f, shape.length * 0.94f), Quaternion.identity, bodyMaterial);
            CreatePrimitive("Angular Body Shell", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, y + shape.bodyHeight * 0.10f, 0f), new Vector3(shape.width * 0.96f, shape.bodyHeight, shape.length), Quaternion.identity, bodyMaterial);

            float hoodLength = shape.length * 0.30f;
            CreatePrimitive("Raised Hood", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, y + shape.bodyHeight * 0.44f, shape.length * 0.29f), new Vector3(shape.width * 0.88f, 0.12f, hoodLength), Quaternion.identity, bodyMaterial);
            CreatePrimitive("Rear Deck", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, y + shape.bodyHeight * 0.43f, -shape.length * 0.34f), new Vector3(shape.width * 0.83f, 0.11f, shape.length * 0.23f), Quaternion.identity, bodyMaterial);

            float cabinZ = shape.cabinOffset;
            float roofY = y + shape.bodyHeight * 0.58f + shape.roofHeight * 0.5f;
            CreatePrimitive("Low-Poly Roof", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, roofY, cabinZ), new Vector3(shape.roofWidth, shape.roofHeight, shape.roofLength), Quaternion.identity, bodyMaterial);
            CreatePrimitive("Front Windscreen", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, roofY - 0.12f, cabinZ + shape.roofLength * 0.43f), new Vector3(shape.roofWidth * 0.91f, 0.045f, 0.47f), Quaternion.Euler(-24f, 0f, 0f), glassMaterial);
            CreatePrimitive("Rear Windscreen", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, roofY - 0.12f, cabinZ - shape.roofLength * 0.43f), new Vector3(shape.roofWidth * 0.91f, 0.045f, 0.43f), Quaternion.Euler(24f, 0f, 0f), glassMaterial);
            CreatePrimitive("Front Bumper", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, y - 0.02f, shape.length * 0.51f), new Vector3(shape.width * 1.02f, 0.16f, 0.14f), Quaternion.identity, metalMaterial);
            CreatePrimitive("Rear Bumper", PrimitiveType.Cube, generatedVisuals,
                new Vector3(0f, y - 0.02f, -shape.length * 0.51f), new Vector3(shape.width * 1.02f, 0.16f, 0.14f), Quaternion.identity, metalMaterial);

            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive("Side Skirt", PrimitiveType.Cube, generatedVisuals,
                    new Vector3(side * halfWidth * 0.91f, y - 0.12f, 0f), new Vector3(0.10f, 0.13f, shape.length * 0.48f), Quaternion.identity, metalMaterial);
                CreatePrimitive("Headlight", PrimitiveType.Cube, generatedVisuals,
                    new Vector3(side * shape.width * 0.34f, y + 0.16f, shape.length * 0.485f), new Vector3(0.34f, 0.12f, 0.045f), Quaternion.identity, headlightMaterial);
                CreatePrimitive("Tail Light", PrimitiveType.Cube, generatedVisuals,
                    new Vector3(side * shape.width * 0.34f, y + 0.17f, -shape.length * 0.485f), new Vector3(0.34f, 0.12f, 0.045f), Quaternion.identity, tailLightMaterial);
            }

            if (shape.rallyLights)
            {
                for (int i = -1; i <= 1; i++)
                    CreatePrimitive("Rally Lamp", PrimitiveType.Sphere, generatedVisuals,
                        new Vector3(i * 0.31f, y + 0.22f, shape.length * 0.505f), new Vector3(0.13f, 0.13f, 0.10f), Quaternion.identity, headlightMaterial);
            }

            if (shape.hasWing)
            {
                float rear = -shape.length * 0.38f;
                CreatePrimitive("Wing Supports", PrimitiveType.Cube, generatedVisuals,
                    new Vector3(0f, shape.wingHeight * 0.78f, rear), new Vector3(0.74f, shape.wingHeight * 0.42f, 0.07f), Quaternion.identity, metalMaterial);
                CreatePrimitive("Rear Wing", PrimitiveType.Cube, generatedVisuals,
                    new Vector3(0f, shape.wingHeight, rear - 0.02f), new Vector3(shape.width * 1.02f, 0.10f, 0.35f), Quaternion.identity, bodyMaterial);
            }

            if (this.vehicleIndex == 2 || this.vehicleIndex == 5 || this.vehicleIndex == 7)
            {
                CreatePrimitive("Hood Accent", PrimitiveType.Cube, generatedVisuals,
                    new Vector3(0f, y + shape.bodyHeight * 0.51f, shape.length * 0.29f), new Vector3(0.12f, 0.035f, shape.length * 0.29f), Quaternion.identity, accentMaterial);
            }
        }

        private GameObject CreatePrimitive(string objectName, PrimitiveType type, Transform parent, Vector3 localPosition,
            Vector3 localScale, Quaternion localRotation, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = objectName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;
            Collider partCollider = part.GetComponent<Collider>();
            if (partCollider != null)
            {
                if (Application.isPlaying)
                    Destroy(partCollider);
                else
                    DestroyImmediate(partCollider);
            }
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            return part;
        }

        private void CreateMaterials(Color paint)
        {
            bodyMaterial = CreateMaterial(paint, 0.30f, 0.52f);
            glassMaterial = CreateMaterial(new Color(0.055f, 0.10f, 0.15f), 0.18f, 0.12f);
            rubberMaterial = CreateMaterial(new Color(0.055f, 0.06f, 0.07f), 0.86f, 0.02f);
            metalMaterial = CreateMaterial(new Color(0.25f, 0.29f, 0.33f), 0.38f, 0.48f);
            headlightMaterial = CreateMaterial(new Color(1f, 0.88f, 0.52f), 0.22f, 0.1f);
            tailLightMaterial = CreateMaterial(new Color(0.88f, 0.035f, 0.025f), 0.24f, 0.12f);
            accentMaterial = CreateMaterial(Color.Lerp(paint, Color.white, 0.40f), 0.28f, 0.15f);
        }

        private static Material CreateMaterial(Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private void RemoveGeneratedParts()
        {
            if (generatedVisuals != null)
            {
                if (Application.isPlaying)
                    Destroy(generatedVisuals.gameObject);
                else
                    DestroyImmediate(generatedVisuals.gameObject);
                generatedVisuals = null;
            }
            if (wheelVisuals != null)
            {
                for (int i = 0; i < wheelVisuals.Length; i++)
                {
                    if (wheelVisuals[i] == null)
                        continue;
                    if (Application.isPlaying)
                        Destroy(wheelVisuals[i].gameObject);
                    else
                        DestroyImmediate(wheelVisuals[i].gameObject);
                }
            }
            if (wheelColliderObjects != null)
            {
                for (int i = 0; i < wheelColliderObjects.Length; i++)
                {
                    if (wheelColliderObjects[i] == null)
                        continue;
                    WheelCollider oldWheel = wheelColliderObjects[i].GetComponent<WheelCollider>();
                    if (oldWheel != null)
                        oldWheel.enabled = false;
                    if (Application.isPlaying)
                        Destroy(wheelColliderObjects[i]);
                    else
                        DestroyImmediate(wheelColliderObjects[i]);
                }
            }
            wheelColliderObjects = null;
            wheelColliders = null;
            wheelVisuals = null;
        }

        private void OnDisable()
        {
            if (wheelColliders == null)
                return;
            for (int i = 0; i < wheelColliders.Length; i++)
            {
                if (wheelColliders[i] == null)
                    continue;
                wheelColliders[i].motorTorque = 0f;
                wheelColliders[i].steerAngle = 0f;
                wheelColliders[i].brakeTorque = 0f;
            }
        }

        private void OnEnable()
        {
            if (wheelColliders == null)
                return;
            for (int i = 0; i < wheelColliders.Length; i++)
            {
                if (wheelColliders[i] != null)
                    wheelColliders[i].brakeTorque = 0f;
            }
        }

        private void OnDestroy()
        {
            DestroyMaterials();
        }

        private void DestroyMaterials()
        {
            DestroyOwnedMaterial(bodyMaterial);
            DestroyOwnedMaterial(glassMaterial);
            DestroyOwnedMaterial(rubberMaterial);
            DestroyOwnedMaterial(metalMaterial);
            DestroyOwnedMaterial(headlightMaterial);
            DestroyOwnedMaterial(tailLightMaterial);
            DestroyOwnedMaterial(accentMaterial);
            bodyMaterial = null;
            glassMaterial = null;
            rubberMaterial = null;
            metalMaterial = null;
            headlightMaterial = null;
            tailLightMaterial = null;
            accentMaterial = null;
        }

        private void DestroyOwnedMaterial(Material material)
        {
            if (material == null)
                return;
            if (Application.isPlaying)
                Destroy(material);
            else
                DestroyImmediate(material);
        }
    }
}
