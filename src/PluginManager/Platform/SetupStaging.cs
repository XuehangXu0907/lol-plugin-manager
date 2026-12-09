using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace PluginManager.Platform
{
    /// <summary>Where the elevated helper keeps its own copy of the Pengu setup while it checks and runs it.</summary>
    public interface ISetupStaging
    {
        /// <summary>Copies the setup into a fresh folder and returns the copy's path.</summary>
        string Stage(string setupPath);

        /// <summary>Deletes the folder that Stage created for this copy.</summary>
        void Remove(string stagedPath);
    }

    /// <summary>
    /// A fresh folder under %SystemRoot%\Temp that only Administrators and SYSTEM can write to, with no rules
    /// inherited from the (user-writable) parent. The setup downloaded by the normal-rights process sits in the
    /// user's %TEMP%, where it could be swapped while the UAC prompt is open; the helper therefore checks and
    /// runs this copy, which a normal-rights process cannot change.
    /// </summary>
    public sealed class AdminOnlyStaging : ISetupStaging
    {
        private const string Prefix = "lol-plugin-manager-";

        public string Stage(string setupPath)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (string.IsNullOrEmpty(windows)) throw new IOException("The Windows folder is unknown.");
            string folder = Path.Combine(windows, "Temp", Prefix + Guid.NewGuid().ToString("N"));
            if (Directory.Exists(folder)) throw new IOException("The staging folder already exists: " + folder);

            Directory.CreateDirectory(folder, FolderSecurity());
            CheckOwnedByAdministrators(folder);

            string staged = Path.Combine(folder, Path.GetFileName(setupPath));
            File.Copy(setupPath, staged, false);
            return staged;
        }

        public void Remove(string stagedPath)
        {
            string folder = Path.GetDirectoryName(stagedPath);
            if (folder == null || !Path.GetFileName(folder).StartsWith(Prefix, StringComparison.Ordinal)) return;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        /// <summary>Owner Administrators; full control for Administrators and SYSTEM only; nothing inherited.</summary>
        internal static DirectorySecurity FolderSecurity()
        {
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            const InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(true, false);
            security.SetOwner(admins);
            security.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
            return security;
        }

        // A folder created by someone else (it existed after all) would carry their owner: refuse it.
        private static void CheckOwnedByAdministrators(string folder)
        {
            DirectorySecurity actual = Directory.GetAccessControl(folder);
            var owner = actual.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
            bool adminOwned = owner != null
                && (owner.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || owner.IsWellKnown(WellKnownSidType.LocalSystemSid));
            if (!adminOwned || !actual.AreAccessRulesProtected)
                throw new InvalidOperationException("The staging folder is not protected: " + folder);
        }
    }
}
