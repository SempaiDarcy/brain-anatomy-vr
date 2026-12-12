using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The ten tests of the challenge stand and the hiding of what covers a structure inside the brain.
/// </summary>
public class BrainLabQuizTests
{
    const string LabScene = "BrainLab_Test";

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        PlayerPrefs.DeleteKey("BrainAnatomy.BestFivePartTimeSeconds");
        SceneManager.LoadScene(LabScene);
        for (var i = 0; i < 10; i++)
            yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        BrainLabReveal.ShowAll();
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        PlayerPrefs.DeleteKey("BrainAnatomy.BestFivePartTimeSeconds");
        yield return null;
    }

    static BrainModelManager Manager => Object.FindAnyObjectByType<BrainModelManager>();
    static BrainLabFindTask Task => Object.FindAnyObjectByType<BrainLabFindTask>();

    static IEnumerable<BrainStructurePart> PartsOf(string key) =>
        Manager.Parts.Where(p => p != null && BrainLabFindTask.Matches(p.TechnicalName, key));

    static bool Shown(BrainStructurePart part) =>
        part.GetComponent<Renderer>().enabled && part.GetComponent<Collider>().enabled;

    static IEnumerator Grab(BrainStructurePart part)
    {
        var go = new GameObject("TestBotHand");
        go.transform.position = part.transform.position;
        var bot = go.AddComponent<XRDirectInteractor>();
        var manager = Object.FindAnyObjectByType<XRInteractionManager>();
        bot.interactionManager = manager;
        yield return null;
        var grab = part.GetComponent<XRGrabInteractable>();
        manager.HoverEnterUnconditionally((IXRHoverInteractor)bot, (IXRHoverInteractable)grab);
        manager.SelectEnterUnconditionally((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
        yield return null;
        manager.SelectExit((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
        Object.Destroy(go);
        yield return null;
    }

    // ---------- the menu ----------

    [UnityTest]
    public IEnumerator Menu_HasTenTestsAndEachStartsItsOwnQuestions()
    {
        var menu = Object.FindAnyObjectByType<BrainLabChallengeMenu>();
        Assert.IsNotNull(menu, "Test stand");
        Assert.AreEqual(10, menu.Buttons.Count, "Ten tests to choose from");
        Assert.IsTrue(menu.gameObject.activeInHierarchy);

        for (var i = 0; i < menu.Buttons.Count; i++)
        {
            menu.Buttons[i].onClick.Invoke();
            yield return null;
            var quiz = BrainLabQuizzes.All[i];
            Assert.AreEqual(i, Task.QuizIndex, quiz.Title);
            Assert.IsTrue(Task.Started, quiz.Title);
            Assert.IsTrue(quiz.Pool.Contains(Task.CurrentTarget), $"{quiz.Title}: question from its own topic");
            StringAssert.Contains(quiz.Title, menu.Buttons[i].GetComponentInChildren<TextMeshProUGUI>().text);
            Assert.AreEqual(BrainLabLook.Teal, menu.Buttons[i].targetGraphic.color, "The running test is marked");
            Assert.IsTrue(menu.gameObject.activeInHierarchy, "The stand stays open for another test");

            var prompt = Task.CurrentPrompt;
            BrainStructureInfo.TryGet(Task.CurrentTarget, out var entry);
            switch (quiz.Kind)
            {
                case BrainLabQuizzes.Ask.Latin: StringAssert.Contains(entry.Latin, prompt); break;
                case BrainLabQuizzes.Ask.Function: StringAssert.EndsWith("?", prompt); break;
                default: StringAssert.Contains(entry.Russian, prompt); break;
            }
        }
    }

    [UnityTest]
    public IEnumerator Quiz_TwoRunsAskDifferentQuestions()
    {
        var sets = new HashSet<string>();
        for (var run = 0; run < 6; run++)
        {
            Task.StartQuiz(BrainLabQuizzes.SpeedIndex);
            yield return null;
            sets.Add(Task.CurrentTarget);
        }
        Assert.Greater(sets.Count, 1, "The first question changes from run to run");
    }

    [UnityTest]
    public IEnumerator Quiz_WrongAnswerSaysWhatItWasAndGivesAHint()
    {
        Task.StartQuiz(0);
        yield return null;
        var target = Task.CurrentTarget;
        var wrong = Manager.Parts.First(p => !BrainLabFindTask.Matches(p.TechnicalName, target) && Shown(p));
        yield return Grab(wrong);
        var feedback = Task.GetComponentsInChildren<TextMeshProUGUI>().First(t => t.text.Contains("Неверно"));
        StringAssert.Contains("Подсказка", feedback.text);
        Assert.AreEqual(target, Task.CurrentTarget, "The question stays");
    }

    // ---------- hiding what covers a structure ----------

    [UnityTest]
    public IEnumerator Reveal_HippocampusHidesWhatCoversItInBothHemispheres()
    {
        yield return null;
        const string target = "Hippocampal Formation";
        Assert.Less(BrainLabReveal.OpenShareOf(Manager, target), BrainLabReveal.OpenShare, "The hippocampus is covered at first");

        var hidden = BrainLabReveal.Reveal(Manager, target);
        Assert.IsNotEmpty(hidden, "Something is hidden");
        foreach (var key in hidden)
        {
            var parts = PartsOf(key).ToList();
            Assert.IsTrue(parts.All(p => !Shown(p)), $"{key}: every piece hidden");
            if (parts.Any(p => p.TechnicalName.EndsWith(".L")) || parts.Any(p => p.TechnicalName.EndsWith(".R")))
                Assert.IsTrue(parts.Any(p => p.TechnicalName.EndsWith(".L")) && parts.Any(p => p.TechnicalName.EndsWith(".R")),
                    $"{key}: hidden in both hemispheres");
        }
        Assert.IsTrue(PartsOf(target).All(Shown), "The hippocampus itself stays");
        Assert.GreaterOrEqual(BrainLabReveal.OpenShareOf(Manager, target), BrainLabReveal.OpenShare, "Now the ray reaches it");

        BrainLabReveal.ShowAll();
        Assert.IsTrue(Manager.Parts.All(Shown), "Everything comes back");
    }

    [UnityTest]
    public IEnumerator Reveal_OuterStructuresHideNothing()
    {
        yield return null;
        foreach (var key in BrainLabQuizzes.Surface)
        {
            Assert.IsEmpty(BrainLabReveal.Reveal(Manager, key), key + " is on the outside");
            Assert.IsTrue(Manager.Parts.All(Shown));
        }
    }

    [UnityTest]
    public IEnumerator Reveal_EveryStructureOfTheModelCanBeReached()
    {
        yield return null;
        var keys = Manager.Parts.Select(p => BrainLabProgress.StructureKey(p.TechnicalName)).Distinct().ToList();
        Assert.AreEqual(BrainStructureInfo.Count, keys.Count);
        var closed = new List<string>();
        foreach (var key in keys.Where(k => !BrainLabQuizzes.Surface.Contains(k)))
        {
            BrainLabReveal.Reveal(Manager, key);
            if (BrainLabReveal.OpenShareOf(Manager, key) < BrainLabReveal.OpenShare)
                closed.Add($"{key} ({BrainLabReveal.OpenShareOf(Manager, key):P0})");
            Assert.IsTrue(PartsOf(key).All(Shown), key + " itself is never hidden");
        }
        BrainLabReveal.ShowAll();
        Assert.IsEmpty(closed, "Still covered: " + string.Join(", ", closed));
    }

    [UnityTest]
    public IEnumerator Quiz_DeepTestHidesAndRestoresAsYouAnswer()
    {
        Task.StartQuiz(8);
        yield return null;
        var anyHidden = false;
        for (var question = 0; question < BrainLabQuizzes.All[8].Questions; question++)
        {
            var target = Task.CurrentTarget;
            Assert.IsNotNull(target);
            Assert.IsTrue(PartsOf(target).All(Shown), target + " can be grabbed");
            // A piece still flying back from the last answer is hidden as soon as it is home.
            Assert.IsTrue(BrainLabReveal.HiddenKeys.All(key => PartsOf(key).Where(p => !p.IsAway).All(p => !Shown(p))), "Hidden in full");
            anyHidden |= BrainLabReveal.HiddenKeys.Count > 0;
            yield return Grab(PartsOf(target).First());
        }

        Assert.IsTrue(anyHidden, "Deep structures needed something hidden");
        yield return new WaitForSeconds(1.5f); // the last answer flies back
        Assert.IsNull(Task.CurrentTarget, "Test finished");
        Assert.IsEmpty(BrainLabReveal.HiddenKeys);
        Assert.IsTrue(Manager.Parts.All(Shown), "The whole brain is back after the test");
        Assert.AreEqual(1, BrainLabProgress.GuidedCompleted);
    }
}
