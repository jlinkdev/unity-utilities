using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace jlinkdev.UnityUtilities.WaterSystem.Development
{
    internal static class WaterLaboratoryCourtyard
    {
        private const string Root = WaterSystemDevelopmentBuilder.Root;
        private const string Framework = "Packages/com.jlinkdev.sample-framework/Runtime/Presentation/Environment/";
        private const string StoneFolder = Framework + "Courtyard Stone/";
        internal const int WaterLayer = 4; // Built-in Water layer, excluded from the courtyard reflection.
        private const float Floor = -2.65f;
        private const float HalfWidth = 9.2f;
        private const float HalfLength = 9.1f;
        private const float Deck = .32f;
        private const float WallTop = 5.8f;
        internal static readonly Vector3 CourtyardCenter = new Vector3(5.15f, 0f, -2.1f);

        // Two wider service bays and four exhibition bays. Values are fractions of the distance
        // to the outside pier, so the two opposing walls and every roof member use one grid.
        private static readonly float[] CrossBeamAxes = { -1f, -.61f, -.21f, .11f, .43f, .71f, 1f };
        private static readonly float[] SidePierAxes = { -1f, -.5f, 0f, .4f, 1f };
        private const float PierSetback = 1.03f;

        internal static void Build()
        {
            var architecture = new GameObject("Pool Architecture").transform;
            // From the waterline station the long wall recedes to the corner behind the second case.
            architecture.SetPositionAndRotation(CourtyardCenter, Quaternion.Euler(0f, -45f, 0f));
            var tile = Stone("Pool Ceramic", new Color(.27f, .39f, .405f), .55f, -.06f);
            tile.SetFloat("_NormalStrength", .35f);
            tile.SetFloat("_JointWidth", .002f);
            tile.SetFloat("_GroutTone", .8f);
            var slate = Stone("Deep Slate", new Color(.355f, .375f, .395f), .82f, -.09f);
            slate.SetFloat("_GroutTone", .96f);
            slate.SetFloat("_NormalStrength", .44f);
            var greySlate = Stone("Grey Slate", new Color(.455f, .472f, .482f), .82f, -.09f);
            greySlate.SetFloat("_GroutTone", .96f);
            greySlate.SetFloat("_NormalStrength", .44f);
            var limestone = Stone("Pale Sandstone", new Color(.51f, .55f, .53f), .50f, -.08f);
            var coping = Stone("Pool Coping", new Color(.55f, .56f, .55f), .62f, .01f);
            var rail = Metal("Brushed Stainless", new Color(.66f, .68f, .69f), .82f, .68f);
            var fins = Surface("Roof Aluminium", Asset<Shader>(Root + "/Shaders/Brushed Aluminium.shader"));
            fins.SetTexture("_BaseMap", Asset<Texture2D>(Root + "/Materials/Brushed Aluminium.png"));
            fins.SetColor("_BaseColor", new Color(.84f, .85f, .86f));
            fins.SetFloat("_Smoothness", .62f);
            fins.SetFloat("_Anisotropy", .66f);
            EditorUtility.SetDirty(fins);
            var band = Metal("Floating Amber", new Color(.48f, .31f, .14f), 0f, .37f);
            band.SetColor("_EmissionColor", new Color(6.7f, 1.8f, .38f));
            // URP Lit rebuilds the emission keyword from these flags when the material is imported.
            band.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            band.EnableKeyword("_EMISSION");

            Box(architecture, "Tiled basin floor", new Vector3(0f, Floor - .15f, 0f),
                new Vector3(2f * HalfWidth + .2f, .3f, 2f * HalfLength + .2f), tile);

            var sconce = Asset<GameObject>(Framework + "Amber Sconce.prefab");
            // Each edge's local +Z points into the pool.
            Edge(architecture, "Far", new Vector3(0, 0, HalfLength), 180, HalfWidth, tile, slate, coping, rail, sconce);
            Edge(architecture, "Near", new Vector3(0, 0, -HalfLength), 0, HalfWidth, tile, slate, coping, rail, sconce);
            Edge(architecture, "Left", new Vector3(-HalfWidth, 0, 0), 90, HalfLength, tile, slate, coping, rail, sconce);
            Edge(architecture, "Right", new Vector3(HalfWidth, 0, 0), -90, HalfLength, tile, greySlate, coping, rail, sconce);

            RoofFins(architecture, fins);
            // These parts are composed in camera/world space independently of the perimeter.
            var instruments = new GameObject("Submerged Test Course").transform;
            var treads = Group(instruments, "Pale tile steps");
            const float tread = .58f;
            for (int i = 0; i < 7; i++)
            {
                float height = .32f + i * .34f;
                Box(treads, "Submerged Step " + (i + 1),
                    new Vector3(2.54f + tread * i, Floor + height * .5f, -4.9f),
                    new Vector3(tread, height, 7.8f), limestone);
            }

            var posts = Group(instruments, "Depth markers");
            const float postWidth = .57f, postDepth = .48f;
            const float capHeight = .15f, stripHeight = .09f, stripInset = .024f;
            for (int i = 0; i < 5; i++)
            {
                float top = -.93f + i * .11f;
                var post = Group(posts, "Depth Column " + (i + 1));
                post.localPosition = new Vector3(-1.16f + i * 2.04f, 0f, -3.325f + i * 2.55f);
                post.localRotation = Quaternion.Euler(0f, 28f, 0f);
                float stripTop = top - capHeight;
                float stripBottom = stripTop - stripHeight;
                Box(post, "Dark tile shaft", new Vector3(0f, (Floor + stripBottom) * .5f, 0f),
                    new Vector3(postWidth, stripBottom - Floor, postDepth), tile);
                Box(post, "Recessed amber diffuser", new Vector3(0f, (stripBottom + stripTop) * .5f, 0f),
                    new Vector3(postWidth - 2f * stripInset, stripHeight, postDepth - 2f * stripInset), band);
                Box(post, "Cap", new Vector3(0f, top - capHeight * .5f, 0f),
                    new Vector3(postWidth, capHeight, postDepth), tile);
            }
            SetDaylight();
        }

        private static void RoofFins(Transform architecture, Material alloy)
        {
            var roof = Group(architecture, "Open sun fins");
            var section = FinMesh();
            float edgeX = HalfWidth + PierSetback;
            const float serviceEave = .60f;
            for (int i = 0; i < CrossBeamAxes.Length; i++)
            {
                float axis = CrossBeamAxes[i] * edgeX + (i == 0 ? serviceEave : 0f);
                Beam("Brushed aluminium beam " + (i + 1), new Vector3(axis, WallTop + .18f, 0f),
                    Quaternion.identity, new Vector3(1f, 1f, 2f * (HalfLength + PierSetback + .14f)));
            }
            foreach (float pier in SidePierAxes)
            {
                Box(roof, "Service eave corbel", new Vector3(-edgeX + serviceEave * .5f, WallTop - .08f,
                    pier * (HalfLength + PierSetback)), new Vector3(serviceEave + .3f, .24f, .40f), alloy);
            }

            // Broad headers at the right-hand piers divide the sunlight on the rear slate.
            float penultimateX = CrossBeamAxes[CrossBeamAxes.Length - 2] * edgeX;
            for (int i = 1; i < SidePierAxes.Length - 1; i++)
            {
                float z = SidePierAxes[i] * (HalfLength + PierSetback);
                Beam("Right perimeter header " + i, new Vector3((edgeX + penultimateX) * .5f, WallTop - .10f, z),
                    Quaternion.Euler(0f, 90f, 0f), new Vector3(2.92f, .65f, edgeX - penultimateX));
            }

            // The raised gallery canopy shades the service walk and leaves open sky between
            // the fins from the waterline station. Its posts bear on the side-wall parapets.
            var gallery = Group(architecture, "Upper service canopy");
            const float canopyHeight = 11.4f, canopyZ = 3.59f, canopyDepth = 6.5f;
            Box(gallery, "Canopy roof", new Vector3(0f, canopyHeight, canopyZ),
                new Vector3(25.3f, .12f, canopyDepth), alloy);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    Box(gallery, "Canopy post", new Vector3(side * edgeX, (WallTop + canopyHeight) * .5f,
                        canopyZ + end * canopyDepth * .43f), new Vector3(.135f, canopyHeight - WallTop, .135f), alloy);
                }
            }

            void Beam(string name, Vector3 center, Quaternion rotation, Vector3 scale)
            {
                var beam = Group(roof, name);
                beam.SetLocalPositionAndRotation(center, rotation);
                beam.localScale = scale;
                beam.gameObject.AddComponent<MeshFilter>().sharedMesh = section;
                beam.gameObject.AddComponent<MeshRenderer>().sharedMaterial = alloy;
            }
        }

        private static Mesh FinMesh()
        {
            const string path = Root + "/Models/Chamfered Roof Fin.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = "Chamfered Roof Fin" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            // A deep, narrow section exposes the brushed vertical face and a thin underside.
            const float x = .205f, y = .34f, bevel = .025f;
            var section = new[] {
                new Vector2(-x + bevel, -y), new Vector2(x - bevel, -y), new Vector2(x, -y + bevel), new Vector2(x, y - bevel),
                new Vector2(x - bevel, y), new Vector2(-x + bevel, y), new Vector2(-x, y - bevel), new Vector2(-x, -y + bevel)
            };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < section.Length; i++)
            {
                var a = section[i];
                var b = section[(i + 1) % section.Length];
                int n = vertices.Count;
                vertices.Add(new Vector3(a.x, a.y, -.5f));
                vertices.Add(new Vector3(b.x, b.y, -.5f));
                vertices.Add(new Vector3(b.x, b.y, .5f));
                vertices.Add(new Vector3(a.x, a.y, .5f));
                float width = Vector2.Distance(a, b);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, width));
                uvs.Add(new Vector2(4f, width));
                uvs.Add(new Vector2(4f, 0f));
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            for (int end = -1; end <= 1; end += 2)
            {
                int n = vertices.Count;
                foreach (var point in section)
                {
                    vertices.Add(new Vector3(point.x, point.y, end * .5f));
                    uvs.Add(point);
                }
                for (int i = 1; i < section.Length - 1; i++)
                {
                    triangles.Add(n);
                    triangles.Add(n + (end < 0 ? i + 1 : i));
                    triangles.Add(n + (end < 0 ? i : i + 1));
                }
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void Edge(Transform parent, string name, Vector3 position, float yaw, float halfSpan,
            Material tile, Material slate, Material coping, Material rail, GameObject sconce)
        {
            var edge = Group(parent, name + " pool edge");
            edge.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            float span = 2f * halfSpan;
            Box(edge, "Pool lining", new Vector3(0f, (Floor + Deck) * .5f, -.13f),
                new Vector3(span + .26f, Deck - Floor, .26f), tile);
            Box(edge, "Coping and service walk", new Vector3(0f, Deck - .085f, -.53f),
                new Vector3(span + 2.10f, .17f, 1.15f), coping);
            float wallHalfSpan = halfSpan + 1.4f;
            if (name == "Left")
            {
                // Open the three sunward service bays above a continuous parapet. Their piers
                // still cast shadows between the areas of direct sunlight on the basin floor.
                const float sill = 1.8f;
                float outsidePier = halfSpan + PierSetback;
                WallPanel("Service parapet", -wallHalfSpan, wallHalfSpan, Deck, sill);
                WallPanel("Corner return", -wallHalfSpan, -outsidePier, sill, WallTop);
                WallPanel("Service wall", -SidePierAxes[1] * outsidePier, wallHalfSpan, sill, WallTop);
            }
            else
            {
                WallPanel("Courtyard wall", -wallHalfSpan, wallHalfSpan, Deck, WallTop);
            }

            void WallPanel(string label, float left, float right, float baseY, float topY)
            {
                Box(edge, label, new Vector3((left + right) * .5f, (baseY + topY) * .5f, -1.21f),
                    new Vector3(right - left, topY - baseY, .30f), slate);
            }

            bool crossWall = name == "Far" || name == "Near";
            var axes = crossWall ? CrossBeamAxes : SidePierAxes;
            for (int i = 0; i < axes.Length; i++)
            {
                // The far and left edges have reversed local X. Keep paired pier axes aligned in courtyard space.
                float x = axes[i] * (halfSpan + PierSetback) * (name == "Far" || name == "Left" ? -1f : 1f);
                // The cross walls carry the corner piers shared with the side walls.
                if (!crossWall && (i == 0 || i == axes.Length - 1)) continue;
                Box(edge, "Wall pier " + (i + 1), new Vector3(x, (Deck + WallTop) * .5f, -PierSetback),
                    new Vector3(.56f, WallTop - Deck, .58f), slate);
                if (crossWall ? i != 2 && i != axes.Length - 1 : i != 2) continue;
                var fixture = (GameObject)PrefabUtility.InstantiatePrefab(sconce, edge);
                fixture.transform.localPosition = new Vector3(x, Deck + 1.26f, -PierSetback + .295f);
                fixture.transform.localScale = Vector3.one * 1.05f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(fixture.transform);
                var lamp = fixture.GetComponentInChildren<Light>();
                lamp.intensity = 2.1f;
                lamp.range = 3.2f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(lamp);
            }
            // Straight stainless tube spans with individual sockets along the walking surface.
            const int bays = 6;
            float end = halfSpan - .35f;
            float railHeight = Deck + .79f;
            for (int i = 0; i <= bays; i++)
            {
                float x = Mathf.Lerp(-end, end, i / (float)bays);
                Rod(edge, "Rail upright " + (i + 1), new Vector3(x, Deck, -.25f), new Vector3(x, railHeight, -.25f), .022f, rail);
            }
            Rod(edge, "Handrail", new Vector3(-end, railHeight, -.25f), new Vector3(end, railHeight, -.25f), .034f, rail);
        }

        private static void SetDaylight()
        {
            string path = Root + "/Settings/Courtyard Daylight.lighting";
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!lighting)
            {
                lighting = new LightingSettings { name = "Courtyard Daylight" };
                AssetDatabase.CreateAsset(lighting, path);
            }
            lighting.bakedGI = false;
            lighting.realtimeGI = false;
            Lightmapping.lightingSettings = lighting;
            EditorUtility.SetDirty(lighting);

            var sky = Surface("Daylight Sky", Asset<Shader>(Root + "/Shaders/Flume Daylight.shader"));
            sky.SetColor("_Horizon", new Color(.50f, 1.17f, 3.15f));
            sky.SetColor("_Zenith", new Color(.17f, .68f, 2.80f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.85f, .94f, 1.10f);
            RenderSettings.ambientEquatorColor = new Color(.72f, .78f, .87f);
            RenderSettings.ambientGroundColor = new Color(.46f, .53f, .60f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = false;
            var sun = new GameObject("Courtyard Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            sun.intensity = 2.85f;
            sun.color = new Color(1f, .94f, .83f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .89f;
            sun.shadowBias = .025f;
            sun.shadowNormalBias = .22f;
            // The sun clears the parapet and throws the roof-fin shadows across the rear slate.
            sun.transform.rotation = Quaternion.Euler(48f, -5f, 0f);
            RenderSettings.sun = sun;
            sky.SetVector("_SunDirection", -sun.transform.forward);

            // Bright sandstone steps return daylight onto the near marker and the case fronts.
            var bounce = new GameObject("Poolside Daylight Bounce").AddComponent<Light>();
            bounce.type = LightType.Spot;
            bounce.lightmapBakeType = LightmapBakeType.Realtime;
            bounce.renderMode = LightRenderMode.ForcePixel;
            bounce.color = new Color(1f, .97f, .90f);
            bounce.range = 21f;
            bounce.intensity = 45f;
            bounce.spotAngle = 112f;
            bounce.innerSpotAngle = 66f;
            bounce.shadows = LightShadows.None;
            bounce.transform.position = new Vector3(4.6f, 2.3f, -5.5f);
            bounce.transform.LookAt(new Vector3(-1.1f, -.9f, -2.9f));

            // Cool skylight entering the open service bays fills the shaded faces of the near marker.
            var skylight = new GameObject("Service Bay Skylight").AddComponent<Light>();
            skylight.type = LightType.Spot;
            skylight.lightmapBakeType = LightmapBakeType.Realtime;
            skylight.renderMode = LightRenderMode.ForcePixel;
            skylight.color = new Color(.88f, .97f, 1f);
            skylight.range = 13f;
            skylight.intensity = 20f;
            skylight.spotAngle = 93f;
            skylight.innerSpotAngle = 60f;
            skylight.shadows = LightShadows.None;
            skylight.transform.position = new Vector3(-2.8f, 2.3f, -6.8f);
            skylight.transform.LookAt(new Vector3(-1.3f, -1.5f, -3.6f));

            var probe = new GameObject("Courtyard Reflection").AddComponent<ReflectionProbe>();
            probe.transform.position = CourtyardCenter + new Vector3(-2.25f, .74f, -1.85f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~(1 << WaterLayer);
            probe.resolution = 256;
            probe.boxProjection = true;
            // URP projects into a world-axis-aligned box. Include the corners of the 45-degree courtyard.
            float planSize = Mathf.Sqrt(2f) * (HalfWidth + HalfLength + 2.8f);
            probe.center = CourtyardCenter + Vector3.up * ((Floor + WallTop) * .5f) - probe.transform.position;
            probe.size = new Vector3(planSize, WallTop - Floor + 1f, planSize);
            probe.farClipPlane = 45f;
        }

        internal static void PlaceWallCaustics(WaterBody water)
        {
            var patches = Group(water.transform, "Wall Caustics");
            patches.localRotation = Quaternion.Euler(0f, -45f, 0f);
            // The projection depth includes both the wall panels and the fronts of their piers.
            float rightWall = HalfWidth + .90f;
            float farWall = HalfLength + .90f;
            water.WallCausticsMode = WallCausticsMode.ArtDirected;
            water.WallCausticPatches = new[]
            {
                Patch("Lower sunlit bay", new Vector3(rightWall, 2.54f, 5.20f), -90f, -56f,
                    new Vector3(7.62f, 3.37f, .86f), 1.53f, 2.99f, .74f, .2f),
                Patch("Upper sunlit bay", new Vector3(rightWall, 3.24f, 2.67f), -90f, -55f,
                    new Vector3(8.28f, 3.26f, .86f), 1.41f, 3.17f, .68f, 1.6f),
                Patch("Near slate panels", new Vector3(-7.02f, 2.03f, farWall), 180f, 26f,
                    new Vector3(8.88f, 5.05f, .86f), .67f, 2.56f, .59f, 3.9f),
                Patch("Sconce-side sunlit bay", new Vector3(rightWall, 2.26f, .52f), -90f, -51f,
                    new Vector3(6.48f, 3.16f, .86f), 1.08f, 2.91f, .55f, 5.2f),
                // Overlapping edges carry the reflection along the shaded wall and around its corner.
                Patch("Case-side slate panels", new Vector3(-3.04f, 2.47f, farWall), 180f, 31f,
                    new Vector3(9.24f, 5.56f, .86f), 1.28f, 2.78f, .7f, 1.05f),
                Patch("Receding slate panels", new Vector3(2.20f, 2.68f, farWall), 180f, 27f,
                    new Vector3(11.36f, 6.3f, .86f), 1.72f, 3.14f, .61f, 4.7f),
                Patch("Far corner panels", new Vector3(7.97f, 2.36f, farWall), 180f, 23f,
                    new Vector3(12.55f, 5.32f, .86f), 1.34f, 3.27f, .80f, 2.85f),
                Patch("Returning corner panels", new Vector3(rightWall, 2.63f, 8.11f), -90f, -48f,
                    new Vector3(9.68f, 4.12f, .86f), .65f, 3.03f, .67f, 2.1f)
            };

            WaterCausticPatch Patch(string name, Vector3 position, float yaw, float roll,
                Vector3 size, float strength, float patternSize, float speed, float phase)
            {
                var projection = Group(patches, name);
                projection.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, roll));
                var patch = projection.gameObject.AddComponent<WaterCausticPatch>();
                patch.Size = size;
                patch.Strength = strength;
                patch.PatternSize = patternSize;
                patch.Speed = speed;
                patch.Phase = phase;
                patch.Softness = .72f;
                return patch;
            }
        }

        internal static Rigidbody[] PlaceCases(WaterBody water)
        {
            var model = Asset<GameObject>(Root + "/Models/Buoyancy Case.fbx");
            var instance = new GameObject("Buoyancy Case");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, instance.transform);
            instance.layer = WaterLayer;
            foreach (var node in visual.GetComponentsInChildren<Transform>(true))
            {
                node.gameObject.layer = WaterLayer;
                PrefabUtility.RecordPrefabInstancePropertyModifications(node.gameObject);
            }
            var collider = instance.AddComponent<BoxCollider>();
            collider.size = new Vector3(1.55f, .94f, .96f);
            var rigidbody = instance.AddComponent<Rigidbody>();
            rigidbody.mass = 20f;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.automaticCenterOfMass = false;
            rigidbody.centerOfMass = new Vector3(0f, -.25f, 0f);
            var buoyancy = instance.AddComponent<WaterBuoyancy>();
            buoyancy.Buoyancy = 2.2f;
            buoyancy.FullSubmersionDepth = .44f;
            buoyancy.LinearDamping = 4f;
            buoyancy.AngularDamping = 3f;
            buoyancy.FloatPoints = new[]
            {
                new Vector3(-.64f, -.20f, -.40f), new Vector3(.64f, -.20f, -.40f),
                new Vector3(-.64f, -.20f, .40f), new Vector3(.64f, -.20f, .40f)
            };
            if (!AssetDatabase.IsValidFolder(Root + "/Prefabs"))
                AssetDatabase.CreateFolder(Root, "Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Root + "/Prefabs/Buoyancy Case.prefab");
            Object.DestroyImmediate(instance);

            var positions = new[] { new Vector3(-1.03f, 0f, -3.95f), new Vector3(1.82f, 0f, .8f), new Vector3(5.55f, 0f, 3.85f) };
            var headings = new[] { -12f, 8f, -9f };
            var result = new Rigidbody[positions.Length];
            for (int i = 0; i < result.Length; i++)
            {
                var prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                prop.name = "Floating Crate " + (i + 1);
                var position = positions[i];
                position.y = water.Sample(position, 0f).Height;
                prop.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, headings[i], 0f));
                var floatation = prop.GetComponent<WaterBuoyancy>();
                floatation.BodyOverride = water;
                PrefabUtility.RecordPrefabInstancePropertyModifications(floatation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(prop);
                PrefabUtility.RecordPrefabInstancePropertyModifications(prop.transform);
                result[i] = prop.GetComponent<Rigidbody>();
            }
            return result;
        }

        private static T Asset<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException("Water Laboratory asset is missing.", path);
        }

        private static Material Stone(string name, Color tint, float spacing, float roughness)
        {
            var material = Surface(name, Asset<Shader>(StoneFolder + "Courtyard Stone.shader"));
            material.SetTexture("_StoneMap", Asset<Texture2D>(StoneFolder + "Cut Stone Albedo.png"));
            material.SetTexture("_NormalMap", Asset<Texture2D>(StoneFolder + "Cut Stone Normal.jpg"));
            material.SetTexture("_RoughnessMap", Asset<Texture2D>(StoneFolder + "Cut Stone Roughness.jpg"));
            material.SetColor("_StoneTint", tint);
            material.SetFloat("_TileSize", spacing);
            material.SetFloat("_JointWidth", .0035f);
            material.SetFloat("_GroutTone", .57f);
            material.SetFloat("_NormalStrength", .62f);
            material.SetFloat("_RoughnessOffset", roughness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Metal(string name, Color color, float metallic, float smoothness)
        {
            var material = Surface(name, Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Surface(string name, Shader shader)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                material.shader = shader;
            else
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static Transform Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = center;
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item.transform;
        }

        private static void Rod(Transform parent, string name, Vector3 start, Vector3 end, float radius, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            item.name = name;
            item.transform.SetParent(parent, false);
            var axis = end - start;
            item.transform.SetLocalPositionAndRotation((start + end) * .5f, Quaternion.FromToRotation(Vector3.up, axis.normalized));
            item.transform.localScale = new Vector3(radius * 2f, axis.magnitude * .5f, radius * 2f);
            Object.DestroyImmediate(item.GetComponent<Collider>());
            item.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
