using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using VRage.Game.Entity;
using Xunit;

namespace SirCorrectifsPulsar.Tests
{
    /// <summary>
    /// Chaque accroche du greffon tient sur le jeu installé (voir <see cref="BancDesCrochets"/>) :
    /// une mise à jour du jeu qui la casse fait échouer le banc le jour même, au lieu de couper
    /// un relevé chez les joueurs. Le studio repasse ce banc à chaque mise à jour du jeu, et
    /// relève la liste des méthodes accrochées (SIR_ACCROCHES_RELEVEES).
    /// </summary>
    // Le banc retire les accroches du greffon à la fin de chaque essai : ces tests passent
    // seuls, l'un après l'autre.
    [Collection(CrochetsSeuls.Nom)]
    public sealed class CrochetsDuJeuTests
    {
        static CrochetsDuJeuTests()
        {
            BancDesCrochets.BrancherLeJeu();
        }

        // Les méthodes du jeu que le greffon accroche (ou dont il encadre l'appel), comme dans
        // le relevé greffes.txt.
        private static readonly string[] LesAccrochesDuReleve =
        {
            "Sir Correctifs Pulsar;ParallelTasks.Parallel.Start(IWork, Action)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Blocks.MyTextPanel.UpdateAfterSimulation10()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Blocks.MyTextPanel.UpdateScreen()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Blocks.MyTextPanelComponent.UpdateAfterSimulation(Boolean, Boolean)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Blocks.MyTextPanelComponent.m_externalSprites_ValueChanged(SyncBase)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyDepositQuery.Start(Vector3I, Vector3I, Int64, MyVoxelBase, Action`2)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDepositGroup.Cleanup()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDepositGroup.OnDepositQueryComplete(List`1, List`1)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDepositGroup.UpdateDeposits(BoundingSphereD&, Int64)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDepositGroup.VoxelMap_OnClose(MyEntity)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetector.MyOreDetector_OnClose(MyEntity)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetector.OnEnabledChanged()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetector.OnUnregisteredFromGridSystems()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetector.Receiver_IsPoweredChanged()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetector.UpdateBeforeSimulation100()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetectorComponent.RemoveVoxelMapsOutOfRange()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.Cube.MyOreDetectorComponent.Update(Vector3D, Int64, Boolean)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyCubeBlock.OnAddedToScene(Object)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyCubeBlock.UpdateVisual()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyCubeGrid.Dispatch(UpdateQueue, Boolean)",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyEntities.Simulate()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyEntities.UpdateAfterSimulation()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyEntities.UpdateBeforeSimulation()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.DispatchOnceBeforeFrame()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.DispatchSimulate()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.UpdateAfterSimulation()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.UpdateAfterSimulation10()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.UpdateAfterSimulation100()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.UpdateBeforeSimulation()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.UpdateBeforeSimulation10()",
            "Sir Correctifs Pulsar;Sandbox.Game.Entities.MyParallelEntityUpdateOrchestrator.UpdateBeforeSimulation100()",
            "Sir Correctifs Pulsar;Sandbox.Game.EntityComponents.MyMultiTextPanelComponent.UpdateScreen(Boolean)",
            "Sir Correctifs Pulsar;Sandbox.Game.Weapons.MyHandDrill.OnControlAcquired(IMyCharacter)",
            "Sir Correctifs Pulsar;Sandbox.Game.Weapons.MyHandDrill.OnControlReleased()",
            "Sir Correctifs Pulsar;Sandbox.Game.Weapons.MyHandDrill.UpdateBeforeSimulation100()",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Common.MyComponentConverter.ConvertActorToTheOldPipeline(IMyActor)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Instancing.MyInstance.SetModel(MyModel, String, Boolean)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Instancing.MyInstanceManager.OnReloadModels(String, MyModel, Boolean, Boolean)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Model.MyModelFactory.CompleteAsyncTasks()",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Model.MyModelFactory.FinalizeLoad(ModelData, Boolean)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Model.MyModelFactory.GetOrCreateModels(String, Boolean)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Model.MyModelFactory.LoadInternal(String, MyModel)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Model.MyModelFactory.LoadInternalAsync(WorkData)",
            "Sir Correctifs Pulsar;VRage.Render11.GeometryStage2.Model.MyModelFactory.ReloadModels()",
            "Sir Correctifs Pulsar;VRage.Render11.Render.MyOffscreenRenderer.Add(MyRenderMessageRenderOffscreenTexture)",
            "Sir Correctifs Pulsar;VRage.Render11.Render.MyOffscreenRenderer.SubmitWork(MyData)",
            "Sir Correctifs Pulsar;VRage.Render11.Render.MyTextureChangeManager.CheckChangesAvailable(MyRenderMessageChangeMaterialTexture)",
            "Sir Correctifs Pulsar;VRage.Render11.Resources.Internal.MyUserGeneratedTexture.SetTextureReady()",
            "Sir Correctifs Pulsar;VRage.Render11.Scene.Components.MyRenderableComponent.RebuildRenderProxies()",
            "Sir Correctifs Pulsar;VRageRender.MyRenderProxy.CreateRenderEntity(String, String, MatrixD, MyMeshDrawTechnique, RenderFlags, CullingOptions, Color, Vector3, Single, Single, Byte, Single, Boolean, Boolean)",
        };

        // Pose les accroches comme au chargement dans le jeu : les mêmes que Init.
        private static void PoserLesAccroches()
        {
            GreffonSirCorrectifsPulsar.PoserLesAccroches(new Harmony(GreffonSirCorrectifsPulsar.Identifiant));
        }

        [Fact]
        public void ToutesLesAccrochesSePosentContreLeJeuInstalle()
        {
            BancDesCrochets.Verifier(PoserLesAccroches, LesAccrochesDuReleve);
        }

        [Fact]
        public void LaListeDesMethodesAccrocheesEstExacte()
        {
            var posees = BancDesCrochets.Lister(PoserLesAccroches);

            Assert.True(LesAccrochesDuReleve.SequenceEqual(posees),
                "Méthodes du jeu attendues :" + Environment.NewLine + string.Join(Environment.NewLine, LesAccrochesDuReleve)
                + Environment.NewLine + "Méthodes du jeu accrochées :" + Environment.NewLine + string.Join(Environment.NewLine, posees));
        }

        [Fact]
        public void UneAccrocheQuiNeSePosePasNommeSaMethode()
        {
            var harmony = new Harmony(GreffonSirCorrectifsPulsar.Identifiant);

            // Une méthode que le jeu n'a plus : le banc la nomme.
            var disparue = Assert.ThrowsAny<Exception>(() => BancDesCrochets.Verifier(
                () => Accroches.Poser(harmony, Suivi.Minerai, "MyEntity.MethodeDisparue",
                    () => Accroches.Methode(typeof(MyEntity), "MethodeDisparue"), "SansParametre", null, typeof(PrefixesDEssai))));
            Assert.Contains("MethodeDisparue", disparue.Message);

            // Des paramètres qui ne collent plus : Harmony refuse, le banc nomme la méthode.
            var refusee = Assert.ThrowsAny<Exception>(() => BancDesCrochets.Verifier(
                () => Accroches.Poser(harmony, Suivi.Minerai, "MyEntity.UpdateBeforeSimulation",
                    () => Accroches.Methode(typeof(MyEntity), "UpdateBeforeSimulation"), "AvecUnParametreInconnu", null, typeof(PrefixesDEssai))));
            Assert.Contains("MyEntity.UpdateBeforeSimulation", refusee.Message);

            // Même après ces échecs, rien ne reste accroché.
            Assert.Empty(BancDesCrochets.Accrochees());
        }

        [Fact]
        public void EcritLeReleveDesAccrochesQuandLaVariableEstPosee()
        {
            var ancien = Environment.GetEnvironmentVariable(BancDesCrochets.VariableDuReleve);
            var dossier = Path.Combine(Path.GetTempPath(), "sir-correctifs-pulsar-releve-" + Guid.NewGuid().ToString("N"));
            var fichier = Path.Combine(dossier, "accroches.txt");
            try
            {
                // Sans la variable, rien n'est écrit.
                Environment.SetEnvironmentVariable(BancDesCrochets.VariableDuReleve, null);
                BancDesCrochets.Lister(PoserLesAccroches);
                Assert.False(File.Exists(fichier));

                Environment.SetEnvironmentVariable(BancDesCrochets.VariableDuReleve, fichier);
                BancDesCrochets.Lister(PoserLesAccroches);

                Assert.True(File.Exists(fichier), "Le relevé n'a pas été écrit dans " + fichier);
                var lignes = File.ReadAllText(fichier)
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                // Une ligne par méthode accrochée, triées, sans doublon.
                Assert.Equal(LesAccrochesDuReleve, lignes);
                Assert.Equal(lignes.OrderBy(l => l, StringComparer.Ordinal), lignes);
                Assert.Equal(lignes.Length, lignes.Distinct().Count());
            }
            finally
            {
                Environment.SetEnvironmentVariable(BancDesCrochets.VariableDuReleve, ancien);
                if (Directory.Exists(dossier))
                    Directory.Delete(dossier, true);
            }
        }

        [Fact]
        public void RetireSesAccrochesALaFin()
        {
            BancDesCrochets.Verifier(PoserLesAccroches, LesAccrochesDuReleve);

            // Le greffon n'est plus propriétaire d'aucune méthode du jeu.
            Assert.Empty(BancDesCrochets.Accrochees());
            foreach (var methode in Harmony.GetAllPatchedMethods())
            {
                var info = Harmony.GetPatchInfo(methode);
                var proprietaires = info == null ? new string[0] : info.Owners.ToArray();
                Assert.DoesNotContain(GreffonSirCorrectifsPulsar.Identifiant, proprietaires);
            }
        }
    }

    /// <summary>Des correctifs d'essai : le premier ne colle à aucun paramètre du jeu.</summary>
    public static class PrefixesDEssai
    {
        public static bool AvecUnParametreInconnu(int parametreQueLeJeuNaPas)
        {
            return true;
        }

        public static bool SansParametre()
        {
            return true;
        }
    }

    [CollectionDefinition(Nom, DisableParallelization = true)]
    public sealed class CrochetsSeuls
    {
        public const string Nom = "Crochets du jeu, seuls";
    }
}
