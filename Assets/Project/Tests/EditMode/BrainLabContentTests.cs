using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The content the learner reads and sees: the card text of every structure, correct Russian anatomy, the colour
/// schemes and their materials, the inner side of the structures, and the scenes themselves (no missing scripts,
/// solid walls, the fade and vignette resources).
/// </summary>
public class BrainLabContentTests
{
    const string ModelPath = "Assets/Project/Models/blender-brain-opt.fbx";
    const string DatabasePath = "Assets/Project/Data/BrainStructureNameDatabase.asset";
    const string HubPath = "Assets/Project/Scenes/BrainLab_Hub.unity";
    const string LabPath = "Assets/Project/Scenes/BrainLab_Test.unity";

    static string[] MeshNames()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Assert.IsNotNull(model, "Brain model is missing");
        return model.GetComponentsInChildren<MeshFilter>(true).Select(filter => filter.name).ToArray();
    }

    // ---------- the info card ----------

    [Test]
    public void StructureInfo_DescribesEveryMeshOfTheModel()
    {
        foreach (var name in MeshNames())
        {
            Assert.IsTrue(BrainStructureInfo.TryGet(name, out var info), name + " has no card");
            Assert.IsFalse(string.IsNullOrWhiteSpace(info.Russian), name + ": Russian name");
            Assert.IsFalse(string.IsNullOrWhiteSpace(info.Latin), name + ": Latin name");
            Assert.IsFalse(string.IsNullOrWhiteSpace(info.Group), name + ": part of the brain");
            Assert.Greater(info.Summary.Length, 60, name + ": the description is too short");
            Assert.Less(info.Summary.Length, 260, name + ": the description does not fit the card");
        }
    }

    [Test]
    public void StructureInfo_HasOneEntryPerStructure()
    {
        var structures = MeshNames().Select(BrainLabProgress.StructureKey).Distinct().ToArray();
        Assert.AreEqual(structures.Length, BrainStructureInfo.Count, "Cards and structures of the model");
        CollectionAssert.AreEquivalent(structures, BrainStructureInfo.Keys.ToArray());
        Assert.AreEqual(BrainLabProgress.CountStructures(MeshNames()), BrainStructureInfo.Count);
    }

    [Test]
    public void StructureInfo_TextHasNoPlaceholdersOrLatinInRussian()
    {
        foreach (var key in BrainStructureInfo.Keys)
        {
            BrainStructureInfo.TryGet(key, out var info);
            foreach (var text in new[] { info.Russian, info.Summary })
            {
                StringAssert.DoesNotContain("TODO", text, key);
                StringAssert.DoesNotContain("[", text, key);
            }
            Assert.IsFalse(info.Russian.Any(c => c is >= 'a' and <= 'z'), key + ": the Russian name has Latin letters: " + info.Russian);
            Assert.IsTrue(char.IsUpper(info.Russian[0]), key + " starts with a capital letter");
            Assert.IsTrue(info.Summary.TrimEnd().EndsWith("."), key + ": the description ends with a full stop");
        }
    }

    [TestCase("Frontal Lobe.L", "левое полушарие")]
    [TestCase("Frontal Lobe.CR", "правое полушарие, центральная часть")]
    [TestCase("Left Cerebellum.M", "левая половина · средняя часть")]
    [TestCase("Right Brain Stem.M", "правая половина · средняя часть")]
    [TestCase("Ventricle.M2", "средняя часть")]
    [TestCase("Thalamus", "")]
    public void StructureInfo_NamesThePiece(string meshName, string expected)
    {
        Assert.AreEqual(expected, BrainStructureInfo.PieceOf(meshName));
    }

    // ---------- Russian names ----------

    [TestCase("Claustrum.L", "Ограда")]
    [TestCase("Fimbria of hippocampus.L", "Бахромка гиппокампа")]
    [TestCase("Locus Ceruleus.L", "Голубое пятно")]
    [TestCase("Septal Nuclei.L", "Ядра перегородки")]
    [TestCase("Lamina terminalis", "Терминальная пластинка")]
    [TestCase("Parahippocampus.L", "Парагиппокампальная извилина")]
    public void RussianName_IsAnatomicallyCorrect(string meshName, string expectedStart)
    {
        if (!MeshNames().Contains(meshName))
            Assert.Ignore(meshName + " is not in this model");
        StringAssert.StartsWith(expectedStart, BrainStructureRussianNameMap.Resolve(meshName));
    }

    [Test]
    public void RussianName_SideIsGenderNeutral()
    {
        foreach (var name in MeshNames())
        {
            var russian = BrainStructureRussianNameMap.Resolve(name);
            foreach (var wrong in new[] { "(левый)", "(правый)", "(левая)", "(правая)", "(левое)", "(правое)" })
                StringAssert.DoesNotContain(wrong, russian, name);
        }
        StringAssert.EndsWith(", слева", BrainStructureRussianNameMap.Resolve("Amygdala.L"));
        StringAssert.EndsWith(", справа", BrainStructureRussianNameMap.Resolve("Amygdala.R"));
    }

    [Test]
    public void NameDatabase_MatchesTheNameMap()
    {
        var database = AssetDatabase.LoadAssetAtPath<BrainStructureNameDatabase>(DatabasePath);
        Assert.IsNotNull(database);
        foreach (var name in MeshNames())
            Assert.AreEqual(BrainStructureRussianNameMap.Resolve(name), database.GetDisplayName(name), name + ": the database is out of date");
    }

    // ---------- colours and materials ----------

    static IEnumerable<BrainLabBrainColors.Scheme> Schemes => System.Enum.GetValues(typeof(BrainLabBrainColors.Scheme)).Cast<BrainLabBrainColors.Scheme>();
    static IEnumerable<BrainLabBrainColors.Region> Regions => System.Enum.GetValues(typeof(BrainLabBrainColors.Region)).Cast<BrainLabBrainColors.Region>();

    [Test]
    public void Colors_EveryMeshBelongsToAPartOfTheBrain()
    {
        var used = new HashSet<BrainLabBrainColors.Region>();
        foreach (var name in MeshNames())
            used.Add(BrainLabBrainColors.RegionOf(name));
        Assert.GreaterOrEqual(used.Count, 12, "The atlas scheme should tell the parts of the brain apart");
        Assert.AreEqual(BrainLabBrainColors.Region.Limbic, BrainLabBrainColors.RegionOf("Hippocampus.L"));
        Assert.AreEqual(BrainLabBrainColors.Region.Temporal, BrainLabBrainColors.RegionOf("Temporal Lobe.R"));
        Assert.AreEqual(BrainLabBrainColors.Region.Diencephalon, BrainLabBrainColors.RegionOf("Hypothalamus"));
    }

    [Test]
    public void Colors_EverySchemeHasOuterInnerAndHighlightMaterials()
    {
        foreach (var scheme in Schemes)
        foreach (var region in Regions)
        {
            var outer = BrainLabBrainColors.MaterialFor(scheme, region);
            var inner = BrainLabBrainColors.InsideFor(scheme, region);
            var glow = BrainLabBrainColors.HighlightOf(outer);
            Assert.IsNotNull(outer, $"{scheme} {region}");
            Assert.IsNotNull(inner, $"{scheme} {region} inside");
            Assert.IsNotNull(glow, $"{scheme} {region} highlight");
            Assert.AreNotSame(outer, inner);
            Assert.AreNotSame(outer, glow);
            Assert.IsTrue(glow.IsKeywordEnabled("_EMISSION"), "The highlight glows");
            Assert.AreSame(outer, BrainLabBrainColors.MaterialFor(scheme, region), "Materials are cached");
            Assert.AreSame(glow, BrainLabBrainColors.HighlightOf(outer), "Highlights are cached");
        }
    }

    [Test]
    public void Colors_InsideIsDarkerThanOutside()
    {
        foreach (var scheme in new[] { BrainLabBrainColors.Scheme.Natural, BrainLabBrainColors.Scheme.Atlas })
        foreach (var region in Regions)
        {
            var outer = BrainLabBrainColors.MaterialFor(scheme, region).GetColor("_BaseColor");
            var inner = BrainLabBrainColors.InsideFor(scheme, region).GetColor("_BaseColor");
            Assert.Less(inner.grayscale, outer.grayscale + 0.001f, $"{scheme} {region}: the cut tissue is darker");
        }
    }

    [Test]
    public void Colors_AtlasColorsAreDistinct()
    {
        var colors = new[]
        {
            BrainLabBrainColors.Region.Frontal, BrainLabBrainColors.Region.Parietal, BrainLabBrainColors.Region.Temporal,
            BrainLabBrainColors.Region.Occipital, BrainLabBrainColors.Region.Cerebellum, BrainLabBrainColors.Region.BrainStem
        }.Select(BrainLabBrainColors.AtlasColor).ToArray();
        for (var i = 0; i < colors.Length; i++)
        for (var j = i + 1; j < colors.Length; j++)
        {
            var difference = Mathf.Abs(colors[i].r - colors[j].r) + Mathf.Abs(colors[i].g - colors[j].g) + Mathf.Abs(colors[i].b - colors[j].b);
            Assert.Greater(difference, 0.15f, $"Lobe colours {i} and {j} are too alike");
        }
    }

    // ---------- solid structures ----------

    [Test]
    public void SolidParts_InsideMeshIsTheSurfaceTurnedInwards()
    {
        var mesh = new Mesh
        {
            vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, new Vector3(1f, 1f, 0f) },
            triangles = new[] { 0, 2, 1, 2, 3, 1 },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }
        };
        mesh.RecalculateNormals();
        try
        {
            var inside = BrainLabSolidParts.InsideOf(mesh);
            Assert.IsNotNull(inside);
            Assert.AreSame(inside, BrainLabSolidParts.InsideOf(mesh), "Built once per mesh");
            Assert.AreEqual(mesh.vertexCount, inside.vertexCount);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 2, 1, 3 }, inside.triangles, "Every triangle is turned round");
            for (var i = 0; i < mesh.vertexCount; i++)
                Assert.AreEqual(-mesh.normals[i], inside.normals[i], "Normals point inwards");
            Assert.AreEqual(mesh.bounds, inside.bounds);
        }
        finally
        {
            Object.DestroyImmediate(mesh);
        }
    }

    [Test]
    public void SolidParts_ModelMeshesCanBeRead()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        Assert.IsNotNull(importer);
        Assert.IsTrue(importer.isReadable, "Read/Write must be on: the inner sides and the showcase colliders are built from the meshes");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            Assert.IsTrue(filter.sharedMesh.isReadable, filter.name);
    }

    [Test]
    public void SolidParts_AddInsideOncePerStructure()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var copy = Object.Instantiate(model);
        try
        {
            var structures = copy.GetComponentsInChildren<MeshRenderer>(true).Length;
            Assert.AreEqual(structures, BrainLabSolidParts.MakeSolid(copy.transform));
            Assert.AreEqual(0, BrainLabSolidParts.MakeSolid(copy.transform), "Running again adds nothing");
            foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != BrainLabSolidParts.InsideName))
            {
                var inside = filter.transform.Find(BrainLabSolidParts.InsideName);
                Assert.IsNotNull(inside, filter.name);
                Assert.AreSame(BrainLabSolidParts.InsideOf(filter.sharedMesh), inside.GetComponent<MeshFilter>().sharedMesh);
                Assert.IsNull(inside.GetComponent<Collider>(), "The inner side never takes the ray");
            }
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }

    // ---------- resources ----------

    [Test]
    public void Fade_UsesTheVignetteResource()
    {
        var prefab = Resources.Load<GameObject>("BrainLabMovementVignette");
        Assert.IsNotNull(prefab, "The fade and the movement vignette share this prefab");
        var renderer = prefab.GetComponentInChildren<MeshRenderer>(true);
        Assert.IsNotNull(renderer);
        Assert.IsNotNull(renderer.GetComponent<MeshFilter>().sharedMesh);
        StringAssert.Contains("TunnelingVignette", renderer.sharedMaterial.shader.name);
        Assert.IsTrue(renderer.sharedMaterial.HasProperty("_ApertureSize"));
    }

    [Test]
    public void Ui_FontAndRoundedSpriteAreAvailable()
    {
        Assert.IsNotNull(Resources.Load<Font>("BrainLabFonts/Inter"));
        var sprite = BrainLabUiStyle.Rounded;
        Assert.IsNotNull(sprite);
        Assert.Greater(sprite.border.x, 0f, "9-sliced");
    }

    // ---------- scenes ----------

    static Scene Open(string path) => EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

    static void Close(Scene scene)
    {
        if (scene.IsValid() && SceneManager.sceneCount > 1)
            EditorSceneManager.CloseScene(scene, true);
    }

    [TestCase(HubPath)]
    [TestCase(LabPath)]
    public void Scene_HasNoMissingScripts(string path)
    {
        var scene = Open(path);
        try
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), path + ": " + transform.name);
        }
        finally
        {
            Close(scene);
        }
    }

    [TestCase(HubPath)]
    [TestCase(LabPath)]
    public void Scene_WallsAndFloorAreSolid(string path)
    {
        var scene = Open(path);
        try
        {
            var walls = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                var name = transform.name;
                if (!name.EndsWith("Wall") && name != "Plane")
                    continue;
                var collider = transform.GetComponent<Collider>();
                Assert.IsNotNull(collider, path + ": " + name + " has no collider");
                Assert.IsFalse(collider.isTrigger, path + ": " + name + " lets the learner through");
                walls++;
            }
            Assert.GreaterOrEqual(walls, 4, path + ": the room has walls and a floor");
        }
        finally
        {
            Close(scene);
        }
    }

    [TestCase(HubPath)]
    [TestCase(LabPath)]
    public void Scene_HasOneRigWithCamera(string path)
    {
        var scene = Open(path);
        try
        {
            var rigs = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Unity.XR.CoreUtils.XROrigin>(true)).ToArray();
            Assert.AreEqual(1, rigs.Length, path);
            Assert.IsNotNull(rigs[0].Camera, "The rig has its camera");
            Assert.IsNotNull(rigs[0].GetComponent<CharacterController>(), "The rig collides with walls");
        }
        finally
        {
            Close(scene);
        }
    }

    // ---------- the start points ----------

    [Test]
    public void StartPoints_LieInsideTheRooms()
    {
        // Hub room: x within ±2.6, z from -7 to -2. Corridor: x within ±1.05, z from -2 to 5.4.
        Assert.That(Mathf.Abs(BrainLabSceneFlow.HubStart.x), Is.LessThan(2.3f));
        Assert.That(BrainLabSceneFlow.HubStart.z, Is.InRange(-6.8f, -2.3f));
        Assert.That(Mathf.Abs(BrainLabSceneFlow.HubReturn.x), Is.LessThan(2.3f));
        Assert.That(BrainLabSceneFlow.HubReturn.z, Is.InRange(-6.8f, -2.3f));
        Assert.That(Mathf.Abs(BrainLabSceneFlow.LabStart.x), Is.LessThan(0.8f));
        Assert.That(BrainLabSceneFlow.LabStart.z, Is.InRange(-1.7f, 5f));
        foreach (var point in new[] { BrainLabSceneFlow.HubStart, BrainLabSceneFlow.HubReturn, BrainLabSceneFlow.LabStart })
            Assert.AreEqual(0f, point.y, "Start points are on the floor");
    }

    [Test]
    public void HeadGuard_EyeHeightLimitsAreSane()
    {
        Assert.Less(BrainLabHeadGuard.MinEyeHeight, BrainLabHeadGuard.StandingEyeHeight);
        Assert.Less(BrainLabHeadGuard.StandingEyeHeight, BrainLabHeadGuard.MaxEyeHeight);
        Assert.Less(BrainLabHeadGuard.MaxEyeHeight, 2.4f, "The head stays under the 3 m ceiling and the 2.1 m doorway");
        Assert.Greater(BrainLabHeadGuard.MinEyeHeight, 1.0f, "The learner cannot sink to the floor");
    }

    // ---------- the ten tests ----------

    [Test]
    public void Quizzes_TenDifferentTests()
    {
        var all = BrainLabQuizzes.All;
        Assert.AreEqual(10, all.Count);
        Assert.AreEqual(10, all.Select(q => q.Title).Distinct().Count(), "Every test has its own name");
        Assert.AreEqual(10, all.Select(q => string.Join(",", q.Pool.OrderBy(k => k))).Distinct().Count(), "No two tests ask about the same set");
        Assert.AreEqual(1, all.Count(q => q.Timed), "One test on time");
        Assert.IsTrue(all[BrainLabQuizzes.SpeedIndex].Timed);
        Assert.IsTrue(all.Any(q => q.Kind == BrainLabQuizzes.Ask.Latin) && all.Any(q => q.Kind == BrainLabQuizzes.Ask.Function),
            "Questions are asked in different ways");
        foreach (var quiz in all)
        {
            Assert.GreaterOrEqual(quiz.Pool.Length, quiz.Questions, quiz.Title + ": enough structures");
            Assert.AreEqual(quiz.Pool.Length, quiz.Pool.Distinct().Count(), quiz.Title + ": no repeats");
            foreach (var key in quiz.Pool)
                Assert.IsTrue(BrainStructureInfo.TryGet(key, out _), $"{quiz.Title}: {key} is a structure of the model");
            Assert.IsFalse(quiz.Title.Contains("—") || quiz.Subtitle.Contains("—"), "No long dashes");
        }
    }

    [Test]
    public void Quizzes_FunctionQuestionsAreRealQuestions()
    {
        Assert.GreaterOrEqual(BrainLabQuizzes.Functions.Count, 10);
        foreach (var pair in BrainLabQuizzes.Functions)
        {
            Assert.IsTrue(BrainStructureInfo.TryGet(pair.Key, out var entry), pair.Key);
            StringAssert.EndsWith("?", pair.Value, pair.Key);
            StringAssert.DoesNotContain(entry.Russian.ToLowerInvariant(), pair.Value.ToLowerInvariant(), pair.Key + ": the question does not give the answer away");
            StringAssert.DoesNotContain("—", pair.Value);
        }
    }

    [Test]
    public void Quizzes_LatinQuestionsHaveOneAnswer()
    {
        var latin = BrainLabQuizzes.All.First(q => q.Kind == BrainLabQuizzes.Ask.Latin);
        var names = latin.Pool.Select(key => { BrainStructureInfo.TryGet(key, out var e); return e.Latin; }).ToList();
        Assert.AreEqual(names.Count, names.Distinct().Count(), "Each Latin name points to one structure");
        CollectionAssert.DoesNotContain(latin.Pool, "Choroid plexus of left lateral ventricle");
    }

    [Test]
    public void Quizzes_DeepTestHasNoOuterStructures()
    {
        var deep = BrainLabQuizzes.All.First(q => q.Title == "Глубокие структуры");
        CollectionAssert.IsNotEmpty(deep.Pool);
        foreach (var key in BrainLabQuizzes.Surface)
            CollectionAssert.DoesNotContain(deep.Pool, key);
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(9)]
    public void Quizzes_PickGivesDistinctQuestionsFromTheTopic(int index)
    {
        var quiz = BrainLabQuizzes.All[index];
        var picked = BrainLabQuizzes.Pick(quiz, null, new System.Random(index));
        Assert.AreEqual(quiz.Questions, picked.Count);
        Assert.AreEqual(picked.Count, picked.Distinct().Count(), "No question twice");
        CollectionAssert.IsSubsetOf(picked, quiz.Pool);
        foreach (var key in picked)
        {
            var question = BrainLabQuizzes.Question(quiz, key);
            Assert.IsFalse(string.IsNullOrWhiteSpace(question));
            StringAssert.DoesNotContain("—", question);
        }
    }

    [Test]
    public void Quizzes_PickSkipsStructuresMissingFromTheModel()
    {
        var quiz = BrainLabQuizzes.All[0];
        var present = new HashSet<string> { "Frontal Lobe", "Cerebellum" };
        var picked = BrainLabQuizzes.Pick(quiz, present, new System.Random(1));
        CollectionAssert.AreEquivalent(present, picked);
    }

    [Test]
    public void Quizzes_RunsDiffer()
    {
        var quiz = BrainLabQuizzes.All[BrainLabQuizzes.SpeedIndex];
        var random = new System.Random(7);
        var runs = Enumerable.Range(0, 5).Select(_ => string.Join(",", BrainLabQuizzes.Pick(quiz, null, random))).Distinct().Count();
        Assert.Greater(runs, 3, "Random questions each run");
    }
}
