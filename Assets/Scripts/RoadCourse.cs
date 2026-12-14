using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreetRacer
{
    public static class TrackCatalog
    {
        public static readonly string[] Names =
        {
            "Neon City",
            "Industrial District",
            "Mountain Highway",
            "Downtown Night",
            "Coastal Highway"
        };
    }

    /// <summary>
    /// Builds a complete, deterministic, low-poly circuit at runtime. All generated objects are
    /// children of this component so rebuilding or destroying the course does not affect the scene.
    /// Path points and sampling methods use world coordinates.
    /// </summary>
    public sealed class RoadCourse : MonoBehaviour
    {
        public const float RoadWidth = 16f;

        private const int PathPointCount = 96;
        private const float GuardrailOffset = 9.55f;
        private const float GroundY = -1.25f;

        public Vector3[] Path { get; private set; }
        public int TrackIndex { get; private set; }

        private readonly List<Mesh> generatedMeshes = new List<Mesh>();
        private readonly List<Material> generatedMaterials = new List<Material>();
        private readonly List<GameObject> generatedChildren = new List<GameObject>();
        private Material asphaltMaterial;
        private Material markingMaterial;
        private Material railMaterial;
        private Material railAccentMaterial;
        private Material buildingMaterial;
        private Material windowMaterial;
        private Material detailMaterial;
        private Material groundMaterial;
        private Material waterMaterial;

        private struct Theme
        {
            public Color asphalt;
            public Color marking;
            public Color edge;
            public Color rail;
            public Color buildingA;
            public Color buildingB;
            public Color window;
            public Color detail;
            public Color ground;
            public Color water;
            public Color ambient;
            public Color fog;
            public float fogDensity;
            public bool wet;
            public bool denseCity;
            public bool industrial;
            public bool mountain;
            public bool downtown;
            public bool coastal;
        }

        /// <summary>Replaces this component's generated course with the requested catalog track.</summary>
        public void Build(int trackIndex)
        {
            TrackIndex = ((trackIndex % TrackCatalog.Names.Length) + TrackCatalog.Names.Length) % TrackCatalog.Names.Length;
            ClearGeneratedCourse();
            Theme theme = GetTheme(TrackIndex);
            CreateMaterials(theme);
            CreatePath(TrackIndex);
            ConfigureAtmosphere(theme);
            CreateGround(theme);
            CreateRoad();
            CreateRoadMarkings(theme);
            CreateGuardrails(theme);
            CreateScenery(theme, TrackIndex);
            CreateTrackFeatures(theme, TrackIndex);
            CreateStreetLights(theme, TrackIndex);
        }

        private void OnDestroy()
        {
            ClearGeneratedCourse();
        }

        /// <summary>Returns a point on the cyclic centerline for progress in [0, 1), in world space.</summary>
        public Vector3 SamplePosition(float normalizedProgress)
        {
            if (Path == null || Path.Length == 0)
                return transform.position;
            float p = Mathf.Repeat(normalizedProgress, 1f) * Path.Length;
            int a = Mathf.FloorToInt(p) % Path.Length;
            int b = (a + 1) % Path.Length;
            return Vector3.Lerp(Path[a], Path[b], p - Mathf.Floor(p));
        }

        /// <summary>Returns the forward tangent of the cyclic centerline at the given progress.</summary>
        public Vector3 SampleForward(float normalizedProgress)
        {
            if (Path == null || Path.Length < 2)
                return transform.forward.sqrMagnitude > 0.0001f ? transform.forward.normalized : Vector3.forward;
            float step = 1f / Path.Length;
            Vector3 forward = SamplePosition(normalizedProgress + step * 0.45f) - SamplePosition(normalizedProgress - step * 0.45f);
            if (forward.sqrMagnitude < 0.000001f)
                forward = Path[(Mathf.FloorToInt(Mathf.Repeat(normalizedProgress, 1f) * Path.Length) + 1) % Path.Length] -
                          Path[Mathf.FloorToInt(Mathf.Repeat(normalizedProgress, 1f) * Path.Length) % Path.Length];
            return forward.sqrMagnitude > 0.000001f ? forward.normalized : transform.forward.normalized;
        }

        /// <summary>Returns the normalized progress of the nearest centerline segment to a world point.</summary>
        public float ClosestProgress(Vector3 position)
        {
            if (Path == null || Path.Length < 2)
                return 0f;
            float bestDistance = float.PositiveInfinity;
            float bestProgress = 0f;
            int count = Path.Length;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = Path[i];
                Vector3 b = Path[(i + 1) % count];
                Vector3 ab = b - a;
                float denominator = ab.sqrMagnitude;
                float t = denominator > 0.000001f ? Mathf.Clamp01(Vector3.Dot(position - a, ab) / denominator) : 0f;
                float distance = (position - (a + ab * t)).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestProgress = (i + t) / count;
                }
            }
            return Mathf.Repeat(bestProgress, 1f);
        }

        private void CreatePath(int index)
        {
            Path = new Vector3[PathPointCount];
            float radiusX = 104f;
            float radiusZ = 76f;
            for (int i = 0; i < PathPointCount; i++)
            {
                float angle = 2f * Mathf.PI * i / PathPointCount;
                float s = Mathf.Sin(angle);
                float c = Mathf.Cos(angle);
                float x = radiusX * s + 7.0f * Mathf.Sin(2f * angle + 0.35f) + 3.0f * Mathf.Sin(3f * angle + 0.6f);
                float z = radiusZ * c + 6.5f * Mathf.Sin(2f * angle - 0.45f) + 2.5f * Mathf.Sin(4f * angle);
                float y = 0f;
                if (index == 2)
                    y = 2.6f * Mathf.Sin(2f * angle + 0.25f) + 1.1f * Mathf.Sin(5f * angle);
                else if (index == 4)
                    y = 0.8f * Mathf.Sin(2f * angle - 0.2f);
                Path[i] = transform.TransformPoint(new Vector3(x, y, z));
            }
        }

        private void CreateRoad()
        {
            Mesh mesh = BuildRibbonMesh(10.65f, 0.035f, 0f, PathPointCount);
            mesh.name = "Road Surface Mesh";
            GameObject road = CreateMeshObject("Road Surface", mesh, asphaltMaterial, true, false);
            road.layer = gameObject.layer;
        }

        private Mesh BuildRibbonMesh(float halfWidth, float lift, float lateralOffset, int count)
        {
            Vector3[] vertices = new Vector3[count * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                Vector3 center = ToLocal(Path[i]);
                Vector3 right = LocalRight(i);
                vertices[i * 2] = center + right * (lateralOffset - halfWidth) + Vector3.up * lift;
                vertices[i * 2 + 1] = center + right * (lateralOffset + halfWidth) + Vector3.up * lift;
                uv[i * 2] = new Vector2(0f, i / 4f);
                uv[i * 2 + 1] = new Vector2(1f, i / 4f);
                int next = (i + 1) % count;
                int t = i * 6;
                triangles[t] = i * 2;
                triangles[t + 1] = next * 2;
                triangles[t + 2] = next * 2 + 1;
                triangles[t + 3] = i * 2;
                triangles[t + 4] = next * 2 + 1;
                triangles[t + 5] = i * 2 + 1;
            }
            Mesh mesh = NewMesh("Generated Ribbon");
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void CreateRoadMarkings(Theme theme)
        {
            MeshAccumulator markings = new MeshAccumulator();
            for (int i = 0; i < PathPointCount; i++)
            {
                int next = (i + 1) % PathPointCount;
                Vector3 a = ToLocal(Path[i]);
                Vector3 b = ToLocal(Path[next]);
                Vector3 ra = LocalRight(i);
                Vector3 rb = LocalRight(next);
                AddStripQuad(markings, a + ra * 7.82f + Vector3.up * 0.075f, b + rb * 7.82f + Vector3.up * 0.075f, 0.20f);
                AddStripQuad(markings, a - ra * 7.82f + Vector3.up * 0.075f, b - rb * 7.82f + Vector3.up * 0.075f, 0.20f);
                if (i % 3 == 0)
                {
                    Vector3 mid = Vector3.Lerp(a, b, 0.5f);
                    Vector3 rmid = (ra + rb).normalized;
                    AddStripQuad(markings, mid + rmid * 2.7f + Vector3.up * 0.08f, mid + rmid * 2.7f + (b - a) * 0.53f + Vector3.up * 0.08f, 0.13f);
                    AddStripQuad(markings, mid - rmid * 2.7f + Vector3.up * 0.08f, mid - rmid * 2.7f + (b - a) * 0.53f + Vector3.up * 0.08f, 0.13f);
                }
            }
            CreateMeshObject("Lane and Edge Accents", markings.ToMesh("Batched Lane Accents"), markingMaterial, false, false);

            // Short, flush inset LEDs on the outer road edge make the circuit legible at night.
            MeshAccumulator leds = new MeshAccumulator();
            for (int i = 0; i < PathPointCount; i += 2)
            {
                int next = (i + 1) % PathPointCount;
                Vector3 a = ToLocal(Path[i]);
                Vector3 b = ToLocal(Path[next]);
                Vector3 ra = LocalRight(i);
                Vector3 rb = LocalRight(next);
                AddStripQuad(leds, a + ra * 8.05f + Vector3.up * 0.09f, b + rb * 8.05f + Vector3.up * 0.09f, 0.09f);
                AddStripQuad(leds, a - ra * 8.05f + Vector3.up * 0.09f, b - rb * 8.05f + Vector3.up * 0.09f, 0.09f);
            }
            CreateMeshObject("Roadside LED Accents", leds.ToMesh("Batched Edge LEDs"), railAccentMaterial, false, false);
        }

        private void AddStripQuad(MeshAccumulator mesh, Vector3 centerA, Vector3 centerB, float width)
        {
            Vector3 direction = centerB - centerA;
            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized * width * 0.5f;
            mesh.AddQuad(centerA + side, centerA - side, centerB - side, centerB + side);
        }

        private void CreateGuardrails(Theme theme)
        {
            MeshAccumulator rail = new MeshAccumulator();
            MeshAccumulator accents = new MeshAccumulator();
            for (int i = 0; i < PathPointCount; i++)
            {
                int next = (i + 1) % PathPointCount;
                Vector3 a = ToLocal(Path[i]);
                Vector3 b = ToLocal(Path[next]);
                Vector3 delta = b - a;
                float length = delta.magnitude + 0.16f;
                Vector3 forward = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 middle = (a + b) * 0.5f;
                AddOrientedBox(rail, middle + right * GuardrailOffset + Vector3.up * 0.55f, right, Vector3.up, forward, 0.38f, 1.10f, length);
                AddOrientedBox(rail, middle - right * GuardrailOffset + Vector3.up * 0.55f, right, Vector3.up, forward, 0.38f, 1.10f, length);
                Vector3 ledgeA = a + LocalRight(i) * GuardrailOffset + Vector3.up * 0.72f;
                Vector3 ledgeB = b + LocalRight(next) * GuardrailOffset + Vector3.up * 0.72f;
                AddStripQuad(accents, ledgeA, ledgeB, 0.075f);
                AddStripQuad(accents, a - LocalRight(i) * GuardrailOffset + Vector3.up * 0.72f, b - LocalRight(next) * GuardrailOffset + Vector3.up * 0.72f, 0.075f);
            }
            CreateMeshObject("Continuous Guardrails", rail.ToMesh("Guardrail Collision Mesh"), railMaterial, true, false);
            CreateMeshObject("Guardrail Light Strips", accents.ToMesh("Guardrail Accent Mesh"), railAccentMaterial, false, false);
        }

        private void CreateGround(Theme theme)
        {
            MeshAccumulator ground = new MeshAccumulator();
            float size = 700f;
            ground.AddQuad(new Vector3(-size, GroundY, -size), new Vector3(-size, GroundY, size),
                new Vector3(size, GroundY, size), new Vector3(size, GroundY, -size));
            CreateMeshObject("Environment Ground", ground.ToMesh("Environment Ground Mesh"), groundMaterial, false, false);
        }

        private void CreateScenery(Theme theme, int index)
        {
            MeshAccumulator buildings = new MeshAccumulator();
            MeshAccumulator windows = new MeshAccumulator();
            MeshAccumulator details = new MeshAccumulator();
            MeshAccumulator vegetation = new MeshAccumulator();
            MeshAccumulator hills = new MeshAccumulator();
            uint random = (uint)(0xA341316Cu + index * 7919);
            int count = theme.denseCity ? 76 : theme.industrial ? 50 : theme.downtown ? 88 : theme.mountain ? 24 : 30;
            for (int i = 0; i < count; i++)
            {
                float progress = (i + 0.25f + Random01(ref random) * 0.5f) / count;
                Vector3 center = SampleLocal(progress);
                Vector3 forward = LocalForward(progress);
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                float sideSign = (i % 2 == 0) ? 1f : -1f;
                float distance = theme.denseCity ? 23f + Random01(ref random) * 31f : theme.industrial ? 26f + Random01(ref random) * 37f : 30f + Random01(ref random) * 55f;
                if (theme.coastal && i % 3 != 0)
                    sideSign = 1f;
                Vector3 basePos = center + right * sideSign * distance;
                basePos.y = Mathf.Max(basePos.y, 0f);
                if (theme.mountain)
                {
                    float hillHeight = 15f + Random01(ref random) * 42f;
                    AddMountain(hills, basePos, right, forward, 13f + Random01(ref random) * 17f, hillHeight, Random01(ref random));
                    if (i % 2 == 0)
                        AddPine(vegetation, basePos + right * sideSign * 10f, 7f + Random01(ref random) * 8f);
                    continue;
                }
                if (theme.coastal && i % 3 == 1)
                {
                    AddRockCliff(hills, basePos, right, forward, 12f + Random01(ref random) * 15f, 7f + Random01(ref random) * 15f);
                    if (i % 4 == 1)
                        AddPalm(vegetation, basePos + right * sideSign * 4f, 8f + Random01(ref random) * 5f, right, forward);
                    continue;
                }

                float width = theme.industrial ? 18f + Random01(ref random) * 16f : theme.downtown ? 13f + Random01(ref random) * 15f : 12f + Random01(ref random) * 18f;
                float depth = theme.industrial ? 18f + Random01(ref random) * 22f : 14f + Random01(ref random) * 19f;
                float height;
                if (theme.industrial)
                    height = 10f + Random01(ref random) * 22f;
                else if (theme.downtown)
                    height = 34f + Random01(ref random) * 82f;
                else if (theme.denseCity)
                    height = 20f + Random01(ref random) * 52f;
                else
                    height = 7f + Random01(ref random) * 17f;
                Vector3 forwardAxis = forward;
                Vector3 rightAxis = right;
                Color blockColor = (i % 2 == 0) ? theme.buildingA : theme.buildingB;
                AddOrientedBox(buildings, basePos + Vector3.up * (height * 0.5f), rightAxis, Vector3.up, forwardAxis, width, height, depth);
                if (theme.industrial)
                {
                    // Large loading-bay bands, rooftop ducting, and sparse smokestacks distinguish the docks.
                    float bayY = 2.4f + (i % 2) * 2.0f;
                    AddOrientedBox(details, basePos + right * sideSign * (width * 0.5f + 0.08f) + Vector3.up * bayY,
                        right, Vector3.up, forward, 0.12f, 2.8f, depth * 0.58f);
                    if (i % 7 == 0)
                    {
                        Vector3 stack = basePos + forward * (depth * 0.28f) + Vector3.up * (height + 5f);
                        AddOrientedBox(details, stack, right, Vector3.up, forward, 2.1f, 12f, 2.1f);
                    }
                }
                else
                {
                    AddWindowBands(windows, basePos, right, forward, width, depth, height, sideSign);
                    if (theme.downtown && i % 5 == 0)
                        AddOrientedBox(details, basePos + Vector3.up * (height + 1.1f), right, Vector3.up, forward, width * 0.68f, 1.8f, depth * 0.65f);
                }
                if (i < 4)
                    AddOrientedBox(details, basePos + Vector3.up * (height + 0.9f), right, Vector3.up, forward, width * 0.62f, 0.8f, depth * 0.55f);
            }

            if (buildings.VertexCount > 0)
                CreateMeshObject("Batched Buildings", buildings.ToMesh("Low Poly Building Blocks"), buildingMaterial, true, false);
            if (windows.VertexCount > 0)
                CreateMeshObject("Emissive Window Bands", windows.ToMesh("Window Strip Mesh"), windowMaterial, false, false);
            if (details.VertexCount > 0)
                CreateMeshObject("Environmental Details", details.ToMesh("Track Detail Mesh"), detailMaterial, false, false);
            if (vegetation.VertexCount > 0)
                CreateMeshObject("Roadside Vegetation", vegetation.ToMesh("Vegetation Mesh"), detailMaterial, false, false);
            if (hills.VertexCount > 0)
                CreateMeshObject(theme.coastal ? "Coastal Cliffs" : "Mountain Ridges", hills.ToMesh("Terrain Feature Mesh"), buildingMaterial, false, false);

            if (theme.coastal)
                CreateCoastalWater(theme);
            if (theme.industrial)
                CreateIndustrialCranes(theme, index);
            if (theme.downtown)
                CreateDowntownOverpass(theme);
            if (theme.mountain)
                CreateMountainPylons(theme);
        }

        private void AddWindowBands(MeshAccumulator mesh, Vector3 basePos, Vector3 right, Vector3 forward, float width, float depth, float height, float sideSign)
        {
            int floors = Mathf.Clamp(Mathf.FloorToInt(height / 4.1f), 2, 22);
            int columns = Mathf.Clamp(Mathf.FloorToInt(width / 2.2f), 3, 11);
            float windowWidth = Mathf.Min(0.52f, width / (columns * 2.2f));
            for (int floor = 0; floor < floors; floor++)
            {
                float y = 2.3f + floor * 3.8f;
                if (y > height - 1.2f) break;
                for (int col = 0; col < columns; col++)
                {
                    float x = -width * 0.40f + col * (width * 0.80f / Mathf.Max(1, columns - 1));
                    Vector3 face = basePos + right * (x + sideSign * (width * 0.501f)) + Vector3.up * y;
                    AddOrientedBox(mesh, face, right, Vector3.up, forward, windowWidth, 0.82f, 0.09f);
                }
                if (floor % 2 == 0)
                {
                    for (int col = 0; col < Mathf.Max(2, columns / 2); col++)
                    {
                        float x = -depth * 0.32f + col * (depth * 0.64f / Mathf.Max(1, columns / 2 - 1));
                        Vector3 face = basePos + forward * (x + depth * 0.501f) + Vector3.up * y;
                        AddOrientedBox(mesh, face, right, Vector3.up, forward, windowWidth, 0.82f, 0.09f);
                    }
                }
            }
        }

        private void CreateTrackFeatures(Theme theme, int index)
        {
            MeshAccumulator feature = new MeshAccumulator();
            // A series of lightweight portal frames gives a strong tunnel/bridge silhouette without blocking cars.
            if (index == 0)
            {
                AddPortal(feature, 0.12f, 18.5f, 11f, 0.9f, true);
                AddPortal(feature, 0.62f, 18.5f, 11f, 0.9f, true);
            }
            else if (index == 1)
            {
                AddPortal(feature, 0.23f, 22f, 13f, 1.1f, false);
                AddPortal(feature, 0.73f, 22f, 13f, 1.1f, false);
            }
            else if (index == 2)
            {
                AddPortal(feature, 0.17f, 20f, 9f, 0.65f, false);
                AddPortal(feature, 0.52f, 20f, 9f, 0.65f, false);
                AddPortal(feature, 0.83f, 20f, 9f, 0.65f, false);
            }
            else if (index == 3)
            {
                AddPortal(feature, 0.25f, 23f, 15f, 1.2f, true);
                AddPortal(feature, 0.75f, 23f, 15f, 1.2f, true);
            }
            else
            {
                AddPortal(feature, 0.30f, 20f, 8f, 0.75f, false);
                AddPortal(feature, 0.79f, 20f, 8f, 0.75f, false);
            }
            CreateMeshObject("Track Landmark Frames", feature.ToMesh("Landmark Frame Mesh"), detailMaterial, false, false);

            MeshAccumulator barriers = new MeshAccumulator();
            if (theme.mountain)
            {
                AddSpanBarrier(barriers, 0.31f, 1.0f, 2.4f, 19.1f);
                AddSpanBarrier(barriers, 0.67f, 1.0f, 2.4f, 19.1f);
            }
            else if (theme.coastal)
            {
                AddSpanBarrier(barriers, 0.42f, 0.75f, 2.1f, 19.5f);
            }
            if (barriers.VertexCount > 0)
                CreateMeshObject("Bridge Deck Features", barriers.ToMesh("Bridge Span Visuals"), railMaterial, false, false);
        }

        private void AddPortal(MeshAccumulator mesh, float progress, float width, float height, float thickness, bool luminous)
        {
            Vector3 center = SampleLocal(progress);
            Vector3 forward = LocalForward(progress);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float half = width * 0.5f;
            AddOrientedBox(mesh, center + right * (-half + thickness * 0.5f) + Vector3.up * (height * 0.5f), right, Vector3.up, forward, thickness, height, thickness);
            AddOrientedBox(mesh, center + right * (half - thickness * 0.5f) + Vector3.up * (height * 0.5f), right, Vector3.up, forward, thickness, height, thickness);
            AddOrientedBox(mesh, center + Vector3.up * (height - thickness * 0.5f), right, Vector3.up, forward, width, thickness, thickness);
            if (luminous)
            {
                // Small over-door bar for a readable portal shape; no collider, and above the vehicle envelope.
                AddOrientedBox(mesh, center + Vector3.up * (height - thickness * 1.7f), right, Vector3.up, forward,
                    width * 0.66f, 0.12f, thickness * 1.08f);
            }
        }

        private void AddSpanBarrier(MeshAccumulator mesh, float progress, float halfLengthProgress, float height, float width)
        {
            Vector3 center = SampleLocal(progress);
            Vector3 f = LocalForward(progress);
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            AddOrientedBox(mesh, center + Vector3.up * height, r, Vector3.up, f, width, 0.22f, 2.3f);
        }

        private void CreateIndustrialCranes(Theme theme, int index)
        {
            MeshAccumulator cranes = new MeshAccumulator();
            for (int i = 0; i < 5; i++)
            {
                float p = 0.08f + i * 0.18f;
                Vector3 center = SampleLocal(p) + LocalRight(p) * (i % 2 == 0 ? 42f : -42f);
                Vector3 f = LocalForward(p);
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
                AddOrientedBox(cranes, center + Vector3.up * 16f, r, Vector3.up, f, 1.2f, 32f, 1.2f);
                AddOrientedBox(cranes, center + Vector3.up * 30f + f * 4f, r, Vector3.up, f, 1.2f, 1.2f, 42f);
                AddOrientedBox(cranes, center + Vector3.up * 20f + f * 17f, r, Vector3.up, f, 0.5f, 18f, 0.5f);
                AddOrientedBox(cranes, center + Vector3.up * 8f + f * 17f, r, Vector3.up, f, 4f, 0.5f, 4f);
            }
            CreateMeshObject("Harbor Gantry Cranes", cranes.ToMesh("Gantry Crane Silhouettes"), detailMaterial, false, false);
        }

        private void CreateDowntownOverpass(Theme theme)
        {
            MeshAccumulator overpass = new MeshAccumulator();
            for (int i = 0; i < 2; i++)
            {
                float p = i == 0 ? 0.39f : 0.88f;
                Vector3 center = SampleLocal(p);
                Vector3 f = LocalForward(p);
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
                AddOrientedBox(overpass, center + Vector3.up * 10f, r, Vector3.up, f, 30f, 1.2f, 5f);
                AddOrientedBox(overpass, center + r * -12f + Vector3.up * 5f, r, Vector3.up, f, 1.2f, 10f, 4f);
                AddOrientedBox(overpass, center + r * 12f + Vector3.up * 5f, r, Vector3.up, f, 1.2f, 10f, 4f);
            }
            CreateMeshObject("Downtown Elevated Crossings", overpass.ToMesh("Elevated Road Silhouette"), buildingMaterial, false, false);
        }

        private void CreateMountainPylons(Theme theme)
        {
            MeshAccumulator pylons = new MeshAccumulator();
            for (int i = 0; i < 4; i++)
            {
                float p = 0.10f + i * 0.25f;
                Vector3 center = SampleLocal(p) + LocalRight(p) * (i % 2 == 0 ? 17f : -17f);
                Vector3 f = LocalForward(p);
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
                AddOrientedBox(pylons, center + Vector3.up * 12f, r, Vector3.up, f, 0.8f, 24f, 0.8f);
                AddOrientedBox(pylons, center + Vector3.up * 23f, r, Vector3.up, f, 0.8f, 0.8f, 37f);
                AddOrientedBox(pylons, center + Vector3.up * 18f, r, Vector3.up, f, 0.45f, 11f, 0.45f);
            }
            CreateMeshObject("Mountain Cableway Pylons", pylons.ToMesh("Cableway Silhouettes"), detailMaterial, false, false);
        }

        private void CreateCoastalWater(Theme theme)
        {
            MeshAccumulator water = new MeshAccumulator();
            water.AddQuad(new Vector3(80f, GroundY + 0.08f, -330f), new Vector3(80f, GroundY + 0.08f, 330f),
                new Vector3(360f, GroundY + 0.08f, 330f), new Vector3(360f, GroundY + 0.08f, -330f));
            CreateMeshObject("Coastal Ocean", water.ToMesh("Ocean Plane"), waterMaterial, false, false);
            MeshAccumulator surf = new MeshAccumulator();
            for (int i = 0; i < 18; i++)
            {
                float z = -270f + i * 31f;
                surf.AddQuad(new Vector3(89f, GroundY + 0.12f, z), new Vector3(89f, GroundY + 0.12f, z + 1.2f),
                    new Vector3(130f, GroundY + 0.12f, z + 1.2f), new Vector3(130f, GroundY + 0.12f, z));
            }
            CreateMeshObject("Ocean Foam Bands", surf.ToMesh("Coastal Foam"), markingMaterial, false, false);
        }

        private void CreateStreetLights(Theme theme, int index)
        {
            MeshAccumulator lampGeometry = new MeshAccumulator();
            for (int i = 0; i < 24; i += (theme.denseCity || theme.downtown ? 2 : 3))
            {
                float p = (float)i / PathPointCount;
                Vector3 center = SampleLocal(p);
                Vector3 f = LocalForward(p);
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
                float side = (i / 2) % 2 == 0 ? 1f : -1f;
                Vector3 basePoint = center + r * side * 12f;
                AddOrientedBox(lampGeometry, basePoint + Vector3.up * 4.5f, r, Vector3.up, f, 0.35f, 9f, 0.35f);
                AddOrientedBox(lampGeometry, basePoint + r * (-side * 1.4f) + Vector3.up * 8.7f, r, Vector3.up, f, 3.2f, 0.22f, 0.35f);
                if (i % 6 == 0)
                    CreateLight("Course Light " + i, basePoint + r * (-side * 1.5f) + Vector3.up * 8.1f, theme.window, 2.0f, 18f);
            }
            CreateMeshObject("Streetlight Poles", lampGeometry.ToMesh("Batched Streetlight Poles"), detailMaterial, false, false);
        }

        private void CreateLight(string name, Vector3 localPosition, Color color, float intensity, float range)
        {
            GameObject go = CreateChild(name);
            go.transform.localPosition = localPosition;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private void AddMountain(MeshAccumulator mesh, Vector3 center, Vector3 right, Vector3 forward, float radius, float height, float seed)
        {
            Vector3 a = center - right * radius - forward * radius * 0.72f;
            Vector3 b = center + right * radius - forward * radius * 0.72f;
            Vector3 c = center + right * radius * 0.75f + forward * radius;
            Vector3 d = center - right * radius * 0.75f + forward * radius;
            Vector3 peak = center + Vector3.up * height;
            Vector3 peak2 = center + right * (seed - 0.5f) * radius * 0.6f + Vector3.up * height * 0.72f + forward * radius * 0.18f;
            mesh.AddTriangle(a, b, peak);
            mesh.AddTriangle(b, c, peak2);
            mesh.AddTriangle(c, d, peak);
            mesh.AddTriangle(d, a, peak2);
            mesh.AddTriangle(a, peak2, peak);
            mesh.AddTriangle(b, peak, peak2);
        }

        private void AddRockCliff(MeshAccumulator mesh, Vector3 center, Vector3 right, Vector3 forward, float radius, float height)
        {
            Vector3 a = center - right * radius - forward * radius;
            Vector3 b = center + right * radius - forward * radius;
            Vector3 c = center + right * radius + forward * radius;
            Vector3 d = center - right * radius + forward * radius;
            Vector3 p1 = center + right * (radius * 0.2f) + Vector3.up * height;
            Vector3 p2 = center - right * (radius * 0.5f) + forward * radius * 0.25f + Vector3.up * height * 0.73f;
            mesh.AddTriangle(a, b, p1); mesh.AddTriangle(b, c, p1);
            mesh.AddTriangle(c, d, p2); mesh.AddTriangle(d, a, p2);
            mesh.AddTriangle(a, p2, p1); mesh.AddTriangle(c, p1, p2);
        }

        private void AddPine(MeshAccumulator mesh, Vector3 position, float height)
        {
            mesh.AddBox(position + Vector3.up * (height * 0.22f), Vector3.right, Vector3.up, Vector3.forward, 0.65f, height * 0.44f, 0.65f);
            AddCone(mesh, position + Vector3.up * (height * 0.42f), 2.5f, height * 0.42f, 6);
            AddCone(mesh, position + Vector3.up * (height * 0.67f), 1.8f, height * 0.34f, 6);
            AddCone(mesh, position + Vector3.up * (height * 0.85f), 1.15f, height * 0.30f, 6);
        }

        private void AddPalm(MeshAccumulator mesh, Vector3 position, float height, Vector3 right, Vector3 forward)
        {
            mesh.AddBox(position + Vector3.up * (height * 0.5f), right, Vector3.up, forward, 0.45f, height, 0.45f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Vector3 dir = right * Mathf.Cos(a) + forward * Mathf.Sin(a);
                mesh.AddBox(position + Vector3.up * (height + 0.1f) + dir * 1.6f, right, Vector3.up, forward, 0.35f, 0.28f, 3.6f);
            }
        }

        private void AddCone(MeshAccumulator mesh, Vector3 baseCenter, float radius, float height, int sides)
        {
            Vector3 top = baseCenter + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = Mathf.PI * 2f * i / sides;
                float a1 = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                mesh.AddTriangle(p0, p1, top);
            }
        }

        private void AddOrientedBox(MeshAccumulator mesh, Vector3 center, Vector3 right, Vector3 up, Vector3 forward, float width, float height, float depth)
        {
            mesh.AddBox(center, right, up, forward, width, height, depth);
        }

        private Vector3 SampleLocal(float progress)
        {
            Vector3 world = SamplePosition(progress);
            return transform.InverseTransformPoint(world);
        }

        private Vector3 LocalForward(float progress)
        {
            Vector3 worldDirection = SampleForward(progress);
            return transform.InverseTransformDirection(worldDirection).normalized;
        }

        private Vector3 LocalRight(int index)
        {
            Vector3 tangent = ToLocal(Path[(index + 1) % Path.Length]) - ToLocal(Path[(index + Path.Length - 1) % Path.Length]);
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.forward;
            return Vector3.Cross(Vector3.up, tangent.normalized).normalized;
        }

        private Vector3 LocalRight(float progress)
        {
            return Vector3.Cross(Vector3.up, LocalForward(progress)).normalized;
        }

        private Vector3 ToLocal(Vector3 worldPosition)
        {
            return transform.InverseTransformPoint(worldPosition);
        }

        private void ConfigureAtmosphere(Theme theme)
        {
            RenderSettings.ambientLight = theme.ambient;
            RenderSettings.fog = true;
            RenderSettings.fogColor = theme.fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = theme.fogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = theme.ambient;
        }

        private void CreateMaterials(Theme theme)
        {
            asphaltMaterial = MakeMaterial("Runtime Wet Asphalt", theme.asphalt, theme.wet ? 0.12f : 0.02f, theme.wet ? 0.82f : 0.25f, false);
            markingMaterial = MakeMaterial("Runtime Lane Accent", theme.marking, 0f, 0.48f, true);
            railMaterial = MakeMaterial("Runtime Guardrail", theme.rail, 0.48f, 0.4f, false);
            railAccentMaterial = MakeMaterial("Runtime Neon Edge", theme.edge, 0f, 0.72f, true);
            buildingMaterial = MakeMaterial("Runtime Building", theme.buildingA, 0.03f, 0.25f, false);
            windowMaterial = MakeMaterial("Runtime Window Emission", theme.window, 0f, 0.45f, true);
            detailMaterial = MakeMaterial("Runtime Environment Detail", theme.detail, 0.08f, 0.32f, theme.denseCity || theme.downtown);
            groundMaterial = MakeMaterial("Runtime Ground", theme.ground, 0f, 0.12f, false);
            waterMaterial = MakeMaterial("Runtime Ocean", theme.water, 0.05f, 0.9f, false);
        }

        private Material MakeMaterial(string name, Color color, float metallic, float smoothness, bool emissive)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material material = new Material(shader);
            material.name = name;
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * 1.7f);
            }
            generatedMaterials.Add(material);
            return material;
        }

        private GameObject CreateMeshObject(string name, Mesh mesh, Material material, bool collider, bool convex)
        {
            if (mesh != null && !generatedMeshes.Contains(mesh))
                generatedMeshes.Add(mesh);
            GameObject go = CreateChild(name);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            if (collider)
            {
                MeshCollider meshCollider = go.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
                meshCollider.convex = convex;
            }
            return go;
        }

        private GameObject CreateChild(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            generatedChildren.Add(go);
            return go;
        }

        private Mesh NewMesh(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            generatedMeshes.Add(mesh);
            return mesh;
        }

        private void ClearGeneratedCourse()
        {
            for (int i = generatedChildren.Count - 1; i >= 0; i--)
            {
                if (generatedChildren[i] != null)
                {
                    if (Application.isPlaying) Destroy(generatedChildren[i]);
                    else DestroyImmediate(generatedChildren[i]);
                }
            }
            generatedChildren.Clear();
            for (int i = 0; i < generatedMeshes.Count; i++)
            {
                if (generatedMeshes[i] == null) continue;
                if (Application.isPlaying) Destroy(generatedMeshes[i]);
                else DestroyImmediate(generatedMeshes[i]);
            }
            generatedMeshes.Clear();
            for (int i = 0; i < generatedMaterials.Count; i++)
            {
                if (generatedMaterials[i] == null) continue;
                if (Application.isPlaying) Destroy(generatedMaterials[i]);
                else DestroyImmediate(generatedMaterials[i]);
            }
            generatedMaterials.Clear();
            Path = null;
        }

        private static Theme GetTheme(int index)
        {
            switch (index)
            {
                case 0: // Neon City: rain-slick streets between tight, glowing blocks.
                    return new Theme
                    {
                        asphalt = new Color(0.055f, 0.075f, 0.11f), marking = new Color(0.24f, 0.93f, 1f), edge = new Color(0.95f, 0.10f, 0.72f),
                        rail = new Color(0.10f, 0.16f, 0.22f), buildingA = new Color(0.045f, 0.065f, 0.12f), buildingB = new Color(0.09f, 0.07f, 0.16f),
                        window = new Color(0.15f, 0.92f, 1f), detail = new Color(0.9f, 0.11f, 0.72f), ground = new Color(0.055f, 0.065f, 0.09f),
                        water = Color.black, ambient = new Color(0.22f, 0.24f, 0.32f), fog = new Color(0.06f, 0.075f, 0.13f), fogDensity = 0.0022f,
                        wet = true, denseCity = true
                    };
                case 1: // Industrial District: freight sheds, smokestacks and harbor gantries.
                    return new Theme
                    {
                        asphalt = new Color(0.16f, 0.17f, 0.17f), marking = new Color(1f, 0.72f, 0.12f), edge = new Color(1f, 0.34f, 0.06f),
                        rail = new Color(0.24f, 0.25f, 0.23f), buildingA = new Color(0.28f, 0.30f, 0.29f), buildingB = new Color(0.36f, 0.31f, 0.24f),
                        window = new Color(1f, 0.65f, 0.22f), detail = new Color(0.82f, 0.27f, 0.10f), ground = new Color(0.20f, 0.20f, 0.18f),
                        water = Color.black, ambient = new Color(0.34f, 0.33f, 0.29f), fog = new Color(0.36f, 0.34f, 0.30f), fogDensity = 0.0018f,
                        wet = false, industrial = true
                    };
                case 2: // Mountain Highway: alpine ridges, pines and cableway pylons.
                    return new Theme
                    {
                        asphalt = new Color(0.18f, 0.20f, 0.21f), marking = new Color(0.97f, 0.94f, 0.78f), edge = new Color(0.97f, 0.58f, 0.10f),
                        rail = new Color(0.34f, 0.37f, 0.39f), buildingA = new Color(0.28f, 0.32f, 0.34f), buildingB = new Color(0.22f, 0.29f, 0.28f),
                        window = new Color(0.97f, 0.78f, 0.42f), detail = new Color(0.45f, 0.39f, 0.28f), ground = new Color(0.18f, 0.26f, 0.19f),
                        water = Color.black, ambient = new Color(0.55f, 0.59f, 0.62f), fog = new Color(0.49f, 0.57f, 0.62f), fogDensity = 0.0010f,
                        wet = false, mountain = true
                    };
                case 3: // Downtown Night: tall glass towers, elevated roads and amber lamps.
                    return new Theme
                    {
                        asphalt = new Color(0.035f, 0.045f, 0.075f), marking = new Color(0.98f, 0.78f, 0.28f), edge = new Color(0.15f, 0.53f, 1f),
                        rail = new Color(0.10f, 0.12f, 0.18f), buildingA = new Color(0.065f, 0.085f, 0.15f), buildingB = new Color(0.11f, 0.12f, 0.19f),
                        window = new Color(1f, 0.72f, 0.30f), detail = new Color(0.17f, 0.42f, 0.96f), ground = new Color(0.055f, 0.06f, 0.09f),
                        water = Color.black, ambient = new Color(0.16f, 0.18f, 0.28f), fog = new Color(0.045f, 0.06f, 0.12f), fogDensity = 0.0027f,
                        wet = true, denseCity = true, downtown = true
                    };
                default: // Coastal Highway: ocean on the seaward side, cliffs, palms and spray.
                    return new Theme
                    {
                        asphalt = new Color(0.19f, 0.22f, 0.22f), marking = new Color(0.96f, 0.91f, 0.72f), edge = new Color(0.15f, 0.88f, 0.89f),
                        rail = new Color(0.46f, 0.52f, 0.51f), buildingA = new Color(0.41f, 0.35f, 0.27f), buildingB = new Color(0.32f, 0.39f, 0.34f),
                        window = new Color(0.99f, 0.79f, 0.50f), detail = new Color(0.17f, 0.48f, 0.43f), ground = new Color(0.25f, 0.35f, 0.27f),
                        water = new Color(0.025f, 0.28f, 0.38f), ambient = new Color(0.52f, 0.63f, 0.66f), fog = new Color(0.39f, 0.61f, 0.66f), fogDensity = 0.0012f,
                        wet = false, coastal = true
                    };
            }
        }

        private static float Random01(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0x00FFFFFFu) / 16777216f;
        }

        private sealed class MeshAccumulator
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();
            public int VertexCount { get { return vertices.Count; } }

            public void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                AddTriangle(a, b, c);
                AddTriangle(a, c, d);
            }

            public void AddBox(Vector3 center, Vector3 right, Vector3 up, Vector3 forward, float width, float height, float depth)
            {
                right = right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
                up = up.sqrMagnitude > 0.0001f ? up.normalized : Vector3.up;
                forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
                Vector3 x = right * (width * 0.5f);
                Vector3 y = up * (height * 0.5f);
                Vector3 z = forward * (depth * 0.5f);
                Vector3 p000 = center - x - y - z;
                Vector3 p001 = center - x - y + z;
                Vector3 p010 = center - x + y - z;
                Vector3 p011 = center - x + y + z;
                Vector3 p100 = center + x - y - z;
                Vector3 p101 = center + x - y + z;
                Vector3 p110 = center + x + y - z;
                Vector3 p111 = center + x + y + z;
                AddQuad(p000, p010, p110, p100);
                AddQuad(p101, p111, p011, p001);
                AddQuad(p001, p011, p010, p000);
                AddQuad(p100, p110, p111, p101);
                AddQuad(p010, p011, p111, p110);
                AddQuad(p100, p101, p001, p000);
            }

            public Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh();
                mesh.name = name;
                if (vertices.Count > 65535)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0, true);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
