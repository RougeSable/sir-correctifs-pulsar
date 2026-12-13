using System;
using System.Linq;
using System.Reflection;

namespace SirCorrectifsPulsar.Tests
{
    /// <summary>
    /// Une plateforme du jeu (VRage.MyVRage.Platform) de substitution. Poser une accroche
    /// fait compiler la méthode du jeu, ce qui exécute le constructeur statique de son type :
    /// celui du moteur de rendu (MyRenderProxy) lit la plateforme, que le jeu pose à son
    /// démarrage et que le banc, qui ne lance pas le jeu, n'a pas. Chaque question posée à la
    /// substitution reçoit une réponse vide.
    /// </summary>
    internal static class PlateformeDeSubstitution
    {
        /// <summary>Pose la substitution si le jeu n'a pas de plateforme ; rend nul, ou la raison de l'échec.</summary>
        internal static string Installer()
        {
            try
            {
                if (VRage.MyVRage.Platform != null)
                    return null;
                var propriete = typeof(VRage.MyVRage).GetProperty("Platform", BindingFlags.Public | BindingFlags.Static);
                propriete.GetSetMethod(true).Invoke(null, new[] { Creer(typeof(VRage.IVRagePlatform)) });
                return null;
            }
            catch (Exception erreur)
            {
                return erreur.ToString();
            }
        }

        internal static object Creer(Type contrat)
        {
            var creer = typeof(DispatchProxy).GetMethods()
                .First(m => m.Name == "Create" && m.GetGenericArguments().Length == 2)
                .MakeGenericMethod(contrat, typeof(Reponses));
            return creer.Invoke(null, null);
        }
    }

    /// <summary>Le mandataire de la plateforme de substitution : des réponses vides, des sous-plateformes de même nature.</summary>
    public class Reponses : DispatchProxy
    {
        protected override object Invoke(MethodInfo methode, object[] arguments)
        {
            var type = methode.ReturnType;
            if (type == typeof(void) || type.IsByRef)
                return null;
            if (type.IsInterface)
                return PlateformeDeSubstitution.Creer(type);
            if (type.IsValueType)
                return Activator.CreateInstance(type);
            return null;
        }
    }
}
