using NUnit.Framework;
using TryAR.Learning;

public class ConceptMapLoaderTests
{
    private static string ToJson(ConceptMapData map)
    {
        return ConceptMapLoader.ToJson(map);
    }

    [Test]
    public void Load_ValidMap_Succeeds()
    {
        ConceptMapLoadResult result = ConceptMapLoader.Load(
            ToJson(LearningTestData.CreateMinimalMap()),
            LearningTestData.AllowedConceptIds,
            LearningTestData.AllowedErrorTypes);

        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));
        Assert.AreEqual("home_network_test", result.Map.mapId);
        Assert.AreEqual(4, result.Map.concepts.Count);
    }

    [Test]
    public void Load_EmptyJson_Fails()
    {
        ConceptMapLoadResult result = ConceptMapLoader.Load("");

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_UnsupportedSchemaVersion_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.schemaVersion = "2.0";

        ConceptMapLoadResult result = ConceptMapLoader.Load(ToJson(map));

        Assert.IsFalse(result.IsValid);
        StringAssert.Contains("schemaVersion", result.Errors[0]);
    }

    [Test]
    public void Load_DuplicateConceptId_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.concepts.Add(LearningTestData.CreateConcept("cable.optical_role", "cable", true));

        ConceptMapLoadResult result = ConceptMapLoader.Load(ToJson(map));

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_CategoryMismatch_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.concepts[0].category = "device";

        ConceptMapLoadResult result = ConceptMapLoader.Load(ToJson(map));

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_InvalidConceptIdFormat_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.concepts[0].conceptId = "CableOpticalRole";

        ConceptMapLoadResult result = ConceptMapLoader.Load(ToJson(map));

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_ObservableConceptOutsideAllowedVocabulary_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.concepts.Add(LearningTestData.CreateConcept("device.sc_role", "device", true));

        ConceptMapLoadResult result = ConceptMapLoader.Load(
            ToJson(map),
            LearningTestData.AllowedConceptIds,
            LearningTestData.AllowedErrorTypes);

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_NonObservableConceptOutsideVocabulary_Succeeds()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.concepts.Add(LearningTestData.CreateConcept("device.sc_role", "device", false));

        ConceptMapLoadResult result = ConceptMapLoader.Load(
            ToJson(map),
            LearningTestData.AllowedConceptIds,
            LearningTestData.AllowedErrorTypes);

        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));
    }

    [Test]
    public void Load_UnknownErrorType_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.concepts[0].relatedErrorTypes.Add("unknown_error");

        ConceptMapLoadResult result = ConceptMapLoader.Load(
            ToJson(map),
            LearningTestData.AllowedConceptIds,
            LearningTestData.AllowedErrorTypes);

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_PrerequisiteToMissingConcept_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.prerequisites.Add(new PrerequisiteEdge { from = "cable.optical_role", to = "device.pc_role" });

        ConceptMapLoadResult result = ConceptMapLoader.Load(ToJson(map));

        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void Load_CyclicPrerequisites_Fails()
    {
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        map.prerequisites.Add(new PrerequisiteEdge { from = "topology.basic_home_network", to = "cable.optical_role" });

        ConceptMapLoadResult result = ConceptMapLoader.Load(ToJson(map));

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Exists(e => e.Contains("循環")));
    }
}
