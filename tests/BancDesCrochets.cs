using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Xunit;

namespace System.Runtime.CompilerServices
{
    // Le jeu vise l'ancien .NET : l'attribut n'y existe pas, le compilateur le reconnaît par son nom.
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    internal sealed class ModuleInitializerAttribute : Attribute
    {
    }
}

namespace SirCorrectifsPulsar.Tests
{
    /// <summary>
    /// Branche le jeu dès le chargement de l'assemblage de tests, avant que le lanceur
    /// n'y cherche les tests : les types du greffon nomment des types du jeu.
    /// </summary>
    internal static class InitialisationDesTests
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void BrancherLeJeu()
        {
            try
            {
                BancDesCrochets.BrancherLeJeu();
            }
            catch (Exception)
            {
                // Le lanceur doit pouvoir lire les tests : le banc dira ce qui manque quand il servira.
            }
        }
    }

    /// <summary>
    /// Les accroches du greffon posées comme au chargement dans le jeu (par
    /// <see cref="GreffonSirCorrectifsPulsar.PoserLesAccroches"/>, le même chemin que
    /// <c>Init</c>), contre les bibliothèques du jeu installé (dossier SE_BIN64), sans lancer
    /// le jeu. Elles sont retirées à la fin, quoi qu'il arrive.
    /// </summary>
    /// <remarks>
    /// Une mise à jour du jeu qui renomme une méthode, change ses paramètres ou la supprime
    /// ne casse rien à la compilation : l'accroche tombe au chargement dans le jeu, et le
    /// relevé avec elle. Ici, le banc échoue le jour même, en nommant la méthode.
    /// Même banc que celui des greffons Torch du studio, mais les accroches passent par
    /// Harmony, pas par Torch.
    /// </remarks>
    internal static class BancDesCrochets
    {
        /// <summary>Le nom du greffon dans le relevé des accroches.</summary>
        internal const string NomDuGreffon = "Sir Correctifs Pulsar";

        /// <summary>La variable d'environnement qui demande le relevé, et dit où l'écrire.</summary>
        internal const string VariableDuReleve = "SIR_ACCROCHES_RELEVEES";

        private static readonly object Verrou = new object();

        // Ce que porte un dossier du jeu complet : Havok, réseau, moteur de rendu.
        private static readonly string[] BibliothequesDuJeu = { "HavokWrapper.dll", "VRage.Network.dll", "VRage.Render11.dll" };

        /// <summary>Le dossier Bin64 du jeu installé, nul s'il manque.</summary>
        internal static readonly string DossierDuJeu = TrouverLeJeu();

        /// <summary>Les autres dossiers Bin64 du jeu, où chercher ce que le premier n'a pas.</summary>
        private static readonly List<string> AutresDossiers = TrouverLesAutres();

        static BancDesCrochets()
        {
            if (DossierDuJeu == null)
                return;
            AppDomain.CurrentDomain.AssemblyResolve += (expediteur, demande) =>
            {
                var nom = new AssemblyName(demande.Name).Name + ".dll";
                var chemin = Path.Combine(DossierDuJeu, nom);
                if (File.Exists(chemin))
                    return Assembly.LoadFrom(chemin);
                foreach (var dossier in AutresDossiers)
                {
                    chemin = Path.Combine(dossier, nom);
                    if (File.Exists(chemin))
                        return Assembly.LoadFrom(chemin);
                }
                return null;
            };
            // Les bibliothèques natives du jeu (Havok…) se cherchent dans ses dossiers.
            var chemins = new List<string> { DossierDuJeu };
            chemins.AddRange(AutresDossiers);
            Environment.SetEnvironmentVariable("PATH", string.Join(";", chemins) + ";" + Environment.GetEnvironmentVariable("PATH"));
        }

        /// <summary>
        /// À appeler avant tout test : le lanceur charge les bibliothèques du jeu qu'une
        /// méthode de test nomme avant de l'exécuter.
        /// </summary>
        internal static bool BrancherLeJeu()
        {
            return DossierDuJeu != null;
        }

        // Les dossiers Bin64 où le jeu se trouve, du plus sûr au moins sûr.
        private static List<string> Candidats()
        {
            var candidats = new List<string>();

            // 1. Le dossier donné par la variable SE_BIN64.
            var variable = Environment.GetEnvironmentVariable("SE_BIN64");
            if (!string.IsNullOrWhiteSpace(variable))
                candidats.Add(variable);

            // 2. Celui que la compilation a trouvé.
            foreach (var meta in typeof(BancDesCrochets).Assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), false).Cast<AssemblyMetadataAttribute>())
            {
                if (meta.Key == "Bin64" && !string.IsNullOrWhiteSpace(meta.Value))
                    candidats.Add(meta.Value);
            }

            // 3. Le jeu recopié dans le bac, en remontant depuis le dossier des tests.
            for (var dossier = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dossier != null; dossier = dossier.Parent)
                candidats.Add(Path.Combine(dossier.FullName, "jeu-installe", "Bin64"));

            // 4. Les emplacements Steam les plus courants.
            foreach (var disque in new[] { "C:", "D:", "E:" })
            {
                candidats.Add(string.Join("\\", disque, "Program Files (x86)", "Steam", "steamapps", "common", "SpaceEngineers", "Bin64"));
                candidats.Add(string.Join("\\", disque, "SteamLibrary", "steamapps", "common", "SpaceEngineers", "Bin64"));
            }

            return candidats
                .Where(c => File.Exists(Path.Combine(c, "Sandbox.Game.dll")))
                .Select(Path.GetFullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Le jeu complet : le dossier de SE_BIN64 s'il porte tout ce que le jeu charge (Havok,
        // réseau, moteur de rendu), sinon le premier dossier du jeu qui le porte, sinon le premier
        // dossier du jeu (la copie partielle du bac : certaines accroches ne s'y poseront pas,
        // et le banc le dira en nommant ce qui manque).
        private static string TrouverLeJeu()
        {
            var candidats = Candidats();
            return candidats.FirstOrDefault(Complet) ?? candidats.FirstOrDefault();
        }

        private static List<string> TrouverLesAutres()
        {
            return Candidats().Where(c => !string.Equals(c, DossierDuJeu, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private static bool Complet(string dossier)
        {
            return BibliothequesDuJeu.All(b => File.Exists(Path.Combine(dossier, b)));
        }

        /// <summary>
        /// Pose les accroches par <paramref name="poser"/>, exige que les méthodes du jeu
        /// accrochées soient exactement <paramref name="attendues"/> (une ligne du relevé :
        /// « nom du greffon;méthode du jeu »), qu'aucune accroche ne reste sans être posée et
        /// qu'aucune ligne d'erreur n'ait été écrite au journal du jeu, écrit le relevé si la
        /// variable SIR_ACCROCHES_RELEVEES est posée, puis retire toutes les accroches du
        /// greffon et exige qu'il n'en reste aucune.
        /// </summary>
        internal static void Verifier(Action poser, params string[] attendues)
        {
            Poser(poser, posees =>
            {
                var voulues = attendues.OrderBy(n => n, StringComparer.Ordinal).ToList();
                var noms = ListeDesNoms(posees.Methodes);

                var absentes = voulues.Except(noms).ToList();
                Assert.True(absentes.Count == 0,
                    "Ces accroches ne se sont pas posées sur le jeu installé (méthode introuvable, paramètres changés ou accroche refusée) : "
                    + string.Join(", ", absentes) + Details(posees) + "\nAccroches posées : " + string.Join(", ", noms));

                Assert.True(posees.NonPosees.Count == 0 && posees.Erreurs.Count == 0,
                    "Des accroches ne se sont pas posées sur le jeu installé" + Details(posees));

                var enTrop = noms.Except(voulues).ToList();
                Assert.True(enTrop.Count == 0,
                    "Ces méthodes du jeu sont accrochées sans être attendues : " + string.Join(", ", enTrop)
                    + "\nAccroches attendues : " + string.Join(", ", voulues));
            });
        }

        /// <summary>
        /// Pose les accroches, rend la liste de ce que le greffon a accroché dans le jeu
        /// (écriture complète de la méthode, triée), et retire tout avant de rendre la main.
        /// </summary>
        internal static List<string> Lister(Action poser)
        {
            List<string> liste = null;
            Poser(poser, posees => liste = ListeDesNoms(posees.Methodes));
            return liste;
        }

        /// <summary>Ce que la pose a donné : les méthodes accrochées, les accroches restées sans pose, les lignes d'erreur du journal.</summary>
        private sealed class Posees
        {
            public List<MethodBase> Methodes;
            public List<string> NonPosees;
            public List<string> Erreurs;
        }

        private static string Details(Posees posees)
        {
            var texte = new StringBuilder();
            if (posees.NonPosees.Count > 0)
                texte.Append("\nAccroches sans pose : ").Append(string.Join(" ; ", posees.NonPosees));
            if (posees.Erreurs.Count > 0)
                texte.Append("\nLignes d'erreur du journal du jeu :\n").Append(string.Join("\n", posees.Erreurs));
            return texte.ToString();
        }

        private static void Poser(Action poser, Action<Posees> verifier)
        {
            if (DossierDuJeu == null)
                throw new InvalidOperationException("Space Engineers est introuvable depuis " + AppDomain.CurrentDomain.BaseDirectory
                                                    + " : donner son dossier Bin64 par la variable SE_BIN64, sans le jeu rien ne serait vérifié.");

            lock (Verrou)
            {
                // Rien de laissé par un autre essai.
                Retirer();
                var plateforme = PlateformeDeSubstitution.Installer();
                var absentes = ChargerLesBibliothequesDuJeu();
                InitialiserLesChemins(absentes);
                var erreurs = new List<string>(absentes);
                var ecriture = EcouterLeJournal(erreurs);
                try
                {
                    try
                    {
                        poser();
                    }
                    catch (Exception erreur)
                    {
                        Assert.Fail("La pose des accroches a échoué : " + Chaine(erreur)
                                    + (plateforme == null ? string.Empty : Environment.NewLine + "Plateforme du jeu de substitution non posée : " + plateforme));
                    }

                    var posees = new Posees
                    {
                        Methodes = MethodesAccrochees(),
                        NonPosees = Accroches.Toutes.Where(a => !a.Posee).Select(Decrire).ToList(),
                        Erreurs = erreurs.ToList(),
                    };
                    verifier(posees);
                    EcrireLeReleve(ListeDesNoms(posees.Methodes));
                }
                finally
                {
                    ecriture.Dispose();
                    Retirer();
                }
                var restantes = Accrochees();
                Assert.True(restantes.Count == 0,
                    "Ces accroches sont restées posées après le retrait : " + string.Join(", ", restantes.Select(NomDeLaMethode)));
            }
        }

        // Le jeu pose ses chemins (contenu, données de l'utilisateur) à son démarrage, et le moteur de rendu
        // les lit en s'initialisant : le banc les pose sur des dossiers temporaires, vides.
        private static void InitialiserLesChemins(List<string> erreurs)
        {
            try
            {
                if (VRage.FileSystem.MyFileSystem.IsInitialized)
                    return;
                var dossier = Path.Combine(Path.GetTempPath(), "sir-correctifs-pulsar-banc-" + Guid.NewGuid().ToString("N"));
                var contenu = Path.Combine(dossier, "Content");
                Directory.CreateDirectory(contenu);
                VRage.FileSystem.MyFileSystem.Init(contenu, Path.Combine(dossier, "Donnees"));
                AppDomain.CurrentDomain.ProcessExit += (expediteur, e) =>
                {
                    try
                    {
                        Directory.Delete(dossier, true);
                    }
                    catch (Exception)
                    {
                    }
                };
            }
            catch (Exception erreur)
            {
                erreurs.Add("chemins du jeu non posés : " + erreur.Message);
            }
        }

        // Le jeu charge ses bibliothèques au démarrage, et le greffon cherche les types du jeu parmi celles qui
        // sont chargées : le banc charge de même celles que le greffon nomme sans les référencer.
        // Rend ce qui n'a pas pu se charger, en lignes d'erreur.
        private static List<string> ChargerLesBibliothequesDuJeu()
        {
            var absentes = new List<string>();
            foreach (var nom in new[] { "VRage.Render11" })
            {
                try
                {
                    Assembly.Load(nom);
                }
                catch (Exception erreur)
                {
                    absentes.Add("bibliothèque du jeu " + nom + " introuvable ou illisible dans " + DossierDuJeu + " : " + erreur.Message);
                }
            }
            return absentes;
        }

        /// <summary>
        /// Les méthodes du jeu que le greffon accroche en ce moment (pour Harmony, celles dont
        /// il est propriétaire), et celles dont il encadre l'appel sans rien y poser : si
        /// l'une change, ce qu'il en relève change avec.
        /// </summary>
        private static List<MethodBase> MethodesAccrochees()
        {
            var methodes = Accrochees();
            foreach (var accroche in Accroches.Toutes)
            {
                if (accroche.Posee && accroche.Methode != null && !methodes.Contains(accroche.Methode))
                    methodes.Add(accroche.Methode);
            }
            return methodes;
        }

        /// <summary>Les méthodes du jeu sur lesquelles Harmony garde une accroche du greffon.</summary>
        internal static List<MethodBase> Accrochees()
        {
            var posees = new List<MethodBase>();
            foreach (var methode in Harmony.GetAllPatchedMethods())
            {
                var info = Harmony.GetPatchInfo(methode);
                if (info != null && info.Owners.Contains(GreffonSirCorrectifsPulsar.Identifiant))
                    posees.Add(methode);
            }
            return posees;
        }

        /// <summary>Retire toutes les accroches du greffon, jamais celles d'un autre.</summary>
        internal static void Retirer()
        {
            new Harmony(GreffonSirCorrectifsPulsar.Identifiant).UnpatchAll(GreffonSirCorrectifsPulsar.Identifiant);
            // L'état que la pose avait laissé dans le greffon.
            Accroches.Toutes.Clear();
        }

        // Le nom d'une accroche restée sans pose : son nom, et sa méthode du jeu si elle est connue.
        private static string Decrire(Accroche accroche)
        {
            return "« " + accroche.Nom + " »" + (accroche.Methode == null ? "" : " (" + NomDeLaMethode(accroche.Methode) + ")");
        }

        // Le journal du jeu du greffon écrit ici, pendant la pose, au lieu de MyLog : le banc
        // ne lance pas le jeu. Les lignes d'erreur (« ERREUR : ») sont gardées.
        private static IDisposable EcouterLeJournal(List<string> erreurs)
        {
            var champ = typeof(JournalDuGreffon).GetField("m_ecrire", BindingFlags.Instance | BindingFlags.NonPublic);
            if (champ == null)
                throw new MissingFieldException(typeof(JournalDuGreffon).Name, "m_ecrire");
            var ancien = champ.GetValue(GreffonSirCorrectifsPulsar.Journal);
            Action<string> ecrire = ligne =>
            {
                if (ligne.Contains(JournalDuGreffon.MarqueDErreur))
                    lock (erreurs)
                        erreurs.Add(PremiereLigne(ligne));
            };
            champ.SetValue(GreffonSirCorrectifsPulsar.Journal, ecrire);
            return new Rendre(() => champ.SetValue(GreffonSirCorrectifsPulsar.Journal, ancien));
        }

        // La ligne d'erreur sans la pile de l'exception : elle dit déjà quelle accroche et quelle faute.
        private static string PremiereLigne(string texte)
        {
            var fin = texte.IndexOfAny(new[] { (char)10, (char)13 });
            return fin < 0 ? texte : texte.Substring(0, fin);
        }

        private sealed class Rendre : IDisposable
        {
            private readonly Action m_rendre;

            public Rendre(Action rendre)
            {
                m_rendre = rendre;
            }

            public void Dispose()
            {
                m_rendre();
            }
        }

        /// <summary>« Espace.Type.Méthode(Type1, Type2) » : même écriture que ReleveDesGreffes.NomDeLaMethode de Sir Correctifs Torch.</summary>
        internal static string NomDeLaMethode(MethodBase methode)
        {
            var type = methode.DeclaringType;
            var parametres = new List<string>();
            try
            {
                foreach (var parametre in methode.GetParameters())
                    parametres.Add(parametre.ParameterType.Name);
            }
            catch (Exception erreur)
            {
                // Un type de paramètre que le jeu installé ne livre pas : la méthode se nomme quand même.
                parametres.Add("?" + erreur.GetType().Name);
            }
            return (type == null ? string.Empty : (type.FullName ?? type.Name) + ".")
                + methode.Name + "(" + string.Join(", ", parametres) + ")";
        }

        /// <summary>Une ligne du relevé par méthode : « nom du greffon;méthode du jeu », triées, sans doublon.</summary>
        internal static List<string> ListeDesNoms(IEnumerable<MethodBase> methodes)
        {
            return methodes
                .Select(m => NomDuGreffon + ";" + NomDeLaMethode(m))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToList();
        }

        // Le relevé, seulement quand la variable d'environnement le demande : un fichier
        // en UTF-8 sans marque, une ligne par méthode accrochée, comme greffes.txt.
        private static void EcrireLeReleve(List<string> lignes)
        {
            var fichier = Environment.GetEnvironmentVariable(VariableDuReleve);
            if (string.IsNullOrWhiteSpace(fichier))
                return;
            var dossier = Path.GetDirectoryName(Path.GetFullPath(fichier));
            if (!string.IsNullOrEmpty(dossier))
                Directory.CreateDirectory(dossier);
            var texte = new StringBuilder();
            foreach (var ligne in lignes)
                texte.Append(ligne).Append("\r\n");
            File.WriteAllText(fichier, texte.ToString(), new UTF8Encoding(false));
        }

        private static string Chaine(Exception erreur)
        {
            var texte = new StringBuilder();
            for (var e = erreur; e != null; e = e.InnerException)
            {
                if (texte.Length > 0)
                    texte.Append(" -> ");
                texte.Append(e.GetType().Name).Append(" : ").Append(e.Message);
            }
            return texte.ToString();
        }
    }
}
