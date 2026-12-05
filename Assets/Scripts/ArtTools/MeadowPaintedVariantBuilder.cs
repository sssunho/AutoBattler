using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RaggedBanner.ArtTools
{
    public static class MeadowPaintedVariantBuilder
    {
        const string _sourceRoot = "Assets/Synty/PolygonNatureBiomes/PNB_Meadow_Forest/Prefabs";
        const string _sourceMaterials = "Assets/Synty/PolygonNatureBiomes/PNB_Meadow_Forest/Materials/";
        const string _painted = "Assets/Art/PainterlyEnvironment/";
        const string _reportPath = "Temp/PaintedVariantReport.txt";
        const string _suffix = "_Painted";

        enum Category
        {
            None,
            Grass,
            Plants,
            Rock,
            Props,
            Ground
        }

        static readonly string[] _outputFolders =
        {
            null,
            _painted + "Grass/Prefabs",
            _painted + "Plants/Prefabs",
            _painted + "Rock/Prefabs",
            _painted + "Props/Prefabs/Meadow",
            _painted + "Ground/Prefabs"
        };

        static readonly string[] _groundPrefixes =
        {
            "SM_Env_Ground_Cliff_Large_",
            "SM_Env_Ground_Mound_Large_"
        };

        static readonly HashSet<string> _protected = new HashSet<string>
        {
            "SM_Env_Grass_Med_Clump_01", "SM_Env_Grass_Med_Clump_02", "SM_Env_Grass_Med_Clump_03",
            "SM_Env_Grass_Short_Clump_01", "SM_Env_Grass_Short_Clump_02", "SM_Env_Grass_Short_Clump_03",
            "SM_Env_Grass_Tall_Clump_01", "SM_Env_Grass_Tall_Clump_02", "SM_Env_Grass_Tall_Clump_03",
            "SM_Env_Grass_Tall_Clump_04", "SM_Env_Grass_Tall_Clump_05",
            "SM_Env_Tree_Meadow_01", "SM_Env_Tree_Meadow_02",
            "SM_Env_Tree_Birch_01", "SM_Env_Tree_Birch_02", "SM_Env_Tree_Birch_03"
        };

        static readonly HashSet<string> _excluded = new HashSet<string>
        {
            "SM_Prop_SciFiCable_01", "SM_Prop_SciFiCable_02",
            "SM_Prop_SciFiCrate_01", "SM_Prop_SciFiCrate_02",
            "SM_Veh_Steam_Car_01", "SM_Bld_Warpgate_01"
        };

        static readonly string[] _excludedPrefixes =
        {
            "SM_Env_Tree_"
        };

        static readonly Dictionary<string, string> _commonMap = new Dictionary<string, string>
        {
            { _sourceMaterials + "PolygonNatureBiomesMeadow_Mat_01.mat", _painted + "Props/Materials/M_Prop_CampAtlas.mat" },
            { _sourceMaterials + "NoWind_Mat_01.mat", _painted + "Props/Materials/M_Prop_CampAtlas.mat" },
            { _sourceMaterials + "Rock_Grass_Triplanar_Meadow_01.mat", _painted + "Rock/Materials/M_Rock_Wall.mat" }
        };

        static readonly Dictionary<string, string> _grassMap = new Dictionary<string, string>
        {
            { _sourceMaterials + "Plants/Grass_Tall_Mat_01.mat", _painted + "Grass/Materials/M_Grass_Tall.mat" },
            { _sourceMaterials + "Plants/Grass_Med_Mat_01.mat", _painted + "Grass/Materials/M_Grass_Medium.mat" },
            { _sourceMaterials + "Plants/Grass_Short_Mat_01.mat", _painted + "Grass/Materials/M_Grass_Short.mat" }
        };

        static readonly Dictionary<string, string> _groundMap = new Dictionary<string, string>
        {
            { _sourceMaterials + "Rock_Grass_Triplanar_Meadow_01.mat", _painted + "Ground/Materials/M_Ground_GrassyRock.mat" }
        };

        static readonly Dictionary<string, string> _plantsMap = new Dictionary<string, string>
        {
            { _sourceMaterials + "Plants/Tree_Mat_01.mat", _painted + "Plants/Materials/M_Bush_Meadow.mat" },
            { _sourceMaterials + "Plants/Tree_Mat_01_Small.mat", _painted + "Plants/Materials/M_Bush_MeadowSmall.mat" },
            { _sourceMaterials + "Plants/Tree_Mat_03.mat", _painted + "Plants/Materials/M_Bush_MeadowDense.mat" },
            { _sourceMaterials + "Plants/Branches_01.mat", _painted + "Plants/Materials/M_Bush_Branches.mat" },
            { _sourceMaterials + "Plants/WildFlowers_01.mat", _painted + "Plants/Materials/M_Flower_Card01.mat" },
            { _sourceMaterials + "Plants/WildFlowers_02.mat", _painted + "Plants/Materials/M_Flower_Card02.mat" },
            { _sourceMaterials + "Plants/WildFlowers_03.mat", _painted + "Plants/Materials/M_Flower_Card03.mat" },
            { _sourceMaterials + "BASEMat_02_Saturated.mat", _painted + "Plants/Materials/M_Flower_MeadowPetals.mat" },
            { _sourceMaterials + "Plants/Flowers_Field_Variation.mat", _painted + "Plants/Materials/M_Flower_Meadow03.mat" },
            { _sourceMaterials + "Plants/Flowers_Flat_Mat_01.mat", _painted + "Plants/Materials/M_Flower_Flat.mat" }
        };

        const string _bushSplitName = "SM_Env_Bush_01";
        const string _bushLod0Renderer = "SM_Env_Bush_01_LOD0";
        const string _bushLod1Renderer = "SM_Env_Bush_01_LOD1";
        const string _bushLod0Mesh = _painted + "Trees/Meshes/SM_Env_Bush_01_LOD0_Split.asset";
        const string _bushLod1Mesh = _painted + "Trees/Meshes/SM_Env_Bush_01_LOD1_Split.asset";
        const string _bushLeaf = _painted + "Plants/Materials/M_Bush_Meadow.mat";
        const string _bushTrunk = _painted + "Trees/Materials/M_Tree_Meadow_Trunk.mat";
        const string _grassMaterialPrefix = "M_Grass_";

        struct RendererPlan
        {
            public Renderer Renderer;
            public Material[] Materials;
            public Mesh Mesh;
            public bool ShadowsOff;
        }

        [MenuItem("RaggedBanner/Art/Build Meadow Painted Variants")]
        static void BuildMenu()
        {
            Build();
        }

        [MenuItem("RaggedBanner/Art/Check Meadow Painted Variants")]
        static void CheckMenu()
        {
            Check();
        }

        public static string Build()
        {
            var report = new StringBuilder();
            var created = new List<string>();
            var updated = new List<string>();
            var skipped = new List<string>();
            var unmapped = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { _sourceRoot });
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    string sourcePath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    string name = Path.GetFileNameWithoutExtension(sourcePath);
                    if (IsExcluded(name))
                    {
                        skipped.Add(name);
                        continue;
                    }

                    Category category = Classify(name, sourcePath);
                    if (category == Category.None)
                    {
                        unmapped.Add(name + " (category)");
                        continue;
                    }

                    string outputPath = _outputFolders[(int)category] + "/" + name + _suffix + ".prefab";
                    GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(outputPath) != null)
                    {
                        GameObject contents = PrefabUtility.LoadPrefabContents(outputPath);
                        try
                        {
                            string error;
                            List<RendererPlan> plans = Plan(contents, name, category, true, out error);
                            if (plans == null)
                            {
                                unmapped.Add(name + " " + error);
                                continue;
                            }

                            Apply(plans);
                            PrefabUtility.SaveAsPrefabAsset(contents, outputPath);
                            updated.Add(outputPath);
                        }
                        finally
                        {
                            PrefabUtility.UnloadPrefabContents(contents);
                        }

                        continue;
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
                    try
                    {
                        string error;
                        List<RendererPlan> plans = Plan(instance, name, category, false, out error);
                        if (plans == null)
                        {
                            unmapped.Add(name + " " + error);
                            continue;
                        }

                        EnsureFolder(_outputFolders[(int)category]);
                        Apply(plans);
                        PrefabUtility.SaveAsPrefabAsset(instance, outputPath);
                        created.Add(outputPath);
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            AppendList(report, "Created", created);
            AppendList(report, "Updated", updated);
            AppendList(report, "Skipped (excluded or protected)", skipped);
            AppendList(report, "Unmapped", unmapped);
            WriteReport(report);
            return report.ToString();
        }

        public static string Check()
        {
            var report = new StringBuilder();
            var problems = new List<string>();
            int checkedCount = 0;
            for (int f = 1; f < _outputFolders.Length; f++)
            {
                if (!AssetDatabase.IsValidFolder(_outputFolders[f]))
                {
                    continue;
                }

                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { _outputFolders[f] });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var variant = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(variant);
                    if (source == null || !AssetDatabase.GetAssetPath(source).StartsWith(_sourceRoot))
                    {
                        continue;
                    }

                    checkedCount++;
                    Renderer[] renderers = variant.GetComponentsInChildren<Renderer>(true);
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        Material[] materials = renderers[r].sharedMaterials;
                        for (int m = 0; m < materials.Length; m++)
                        {
                            if (materials[m] == null || !materials[m].shader.name.StartsWith("RaggedBanner/"))
                            {
                                problems.Add(path + " " + renderers[r].name + "[" + m + "]");
                            }
                        }

                        if (f == (int)Category.Grass && renderers[r].shadowCastingMode != ShadowCastingMode.Off)
                        {
                            problems.Add(path + " " + renderers[r].name + " casts shadows");
                        }
                    }
                }
            }

            report.Append("Checked ").Append(checkedCount).Append('\n');
            AppendList(report, "Problems", problems);
            WriteReport(report);
            return report.ToString();
        }

        static bool IsExcluded(string name)
        {
            if (_protected.Contains(name) || _excluded.Contains(name))
            {
                return true;
            }

            for (int i = 0; i < _excludedPrefixes.Length; i++)
            {
                if (name.StartsWith(_excludedPrefixes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        static Category Classify(string name, string sourcePath)
        {
            if (sourcePath.StartsWith(_sourceRoot + "/Props/") || name.StartsWith("SM_Prop_Stonewall_"))
            {
                return Category.Props;
            }

            if (name.StartsWith("SM_Env_Grass_"))
            {
                return Category.Grass;
            }

            for (int i = 0; i < _groundPrefixes.Length; i++)
            {
                if (name.StartsWith(_groundPrefixes[i]))
                {
                    return Category.Ground;
                }
            }

            if (name.StartsWith("SM_Env_Rock_"))
            {
                return Category.Rock;
            }

            if (name.StartsWith("SM_Env_Bush_") || name.StartsWith("SM_Env_Flowers_") ||
                name.StartsWith("SM_Env_Wildflowers_") || name.StartsWith("SM_Prop_Leaves_") ||
                name.StartsWith("SM_Env_Lillies_") || name.StartsWith("SM_Env_Sunflower_") ||
                name.StartsWith("SM_Env_CropField_") || name.StartsWith("SM_Env_Ground_Cover_"))
            {
                return Category.Plants;
            }

            return Category.None;
        }

        static List<RendererPlan> Plan(GameObject root, string name, Category category, bool fromVariant,
            out string error)
        {
            error = null;
            var plans = new List<RendererPlan>();
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (!(renderer is MeshRenderer))
                {
                    error = renderer.name + " is not a MeshRenderer";
                    return null;
                }

                var plan = new RendererPlan { Renderer = renderer };
                if (name == _bushSplitName)
                {
                    string meshPath = renderer.name == _bushLod0Renderer ? _bushLod0Mesh
                        : renderer.name == _bushLod1Renderer ? _bushLod1Mesh : null;
                    plan.Mesh = meshPath == null ? null : AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    var leaf = AssetDatabase.LoadAssetAtPath<Material>(_bushLeaf);
                    var trunk = AssetDatabase.LoadAssetAtPath<Material>(_bushTrunk);
                    if (plan.Mesh == null || leaf == null || trunk == null ||
                        renderer.GetComponent<MeshFilter>() == null)
                    {
                        error = renderer.name + " split mesh or material missing";
                        return null;
                    }

                    plan.Materials = new[] { leaf, trunk };
                    plans.Add(plan);
                    continue;
                }

                Material[] current = SourceMaterials(renderer, fromVariant);
                if (current == null)
                {
                    error = renderer.name + " has no source renderer";
                    return null;
                }

                plan.Materials = new Material[current.Length];
                for (int m = 0; m < current.Length; m++)
                {
                    Material mapped = Map(current[m], category);
                    if (mapped == null)
                    {
                        error = renderer.name + "[" + m + "] " + (current[m] == null ? "null" : current[m].name);
                        return null;
                    }

                    plan.Materials[m] = mapped;
                    if (mapped.name.StartsWith(_grassMaterialPrefix))
                    {
                        plan.ShadowsOff = true;
                    }
                }

                plans.Add(plan);
            }

            if (plans.Count == 0)
            {
                error = "no renderers";
                return null;
            }

            return plans;
        }

        static Material[] SourceMaterials(Renderer renderer, bool fromVariant)
        {
            if (!fromVariant)
            {
                return renderer.sharedMaterials;
            }

            var source = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
            return source == null ? null : source.sharedMaterials;
        }

        static Material Map(Material source, Category category)
        {
            if (source == null)
            {
                return null;
            }

            string path = AssetDatabase.GetAssetPath(source);
            string target;
            Dictionary<string, string> map = category == Category.Grass ? _grassMap
                : category == Category.Plants ? _plantsMap
                : category == Category.Ground ? _groundMap : null;
            if (map != null && map.TryGetValue(path, out target))
            {
                return AssetDatabase.LoadAssetAtPath<Material>(target);
            }

            if (_commonMap.TryGetValue(path, out target))
            {
                return AssetDatabase.LoadAssetAtPath<Material>(target);
            }

            return null;
        }

        static void Apply(List<RendererPlan> plans)
        {
            for (int i = 0; i < plans.Count; i++)
            {
                RendererPlan plan = plans[i];
                plan.Renderer.sharedMaterials = plan.Materials;
                if (plan.ShadowsOff)
                {
                    plan.Renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                PrefabUtility.RecordPrefabInstancePropertyModifications(plan.Renderer);
                if (plan.Mesh != null)
                {
                    var filter = plan.Renderer.GetComponent<MeshFilter>();
                    filter.sharedMesh = plan.Mesh;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                }
            }
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static void AppendList(StringBuilder report, string title, List<string> items)
        {
            report.Append(title).Append(": ").Append(items.Count).Append('\n');
            for (int i = 0; i < items.Count; i++)
            {
                report.Append("  ").Append(items[i]).Append('\n');
            }
        }

        static void WriteReport(StringBuilder report)
        {
            File.WriteAllText(_reportPath, report.ToString());
        }
    }
}
