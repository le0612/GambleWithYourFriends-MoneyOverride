using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace GwfMoneyOverride
{
    /// <summary>
    /// Overrides the player balance in "Gamble With Your Friends".
    /// The value is read from BepInEx/plugins/money_target.txt.
    /// Write 0 (or "off") to disable. Press F9 in game to toggle.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, "1.1.0")]
    public class MoneyOverridePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "gwf.money.override";
        public const string PluginName = "GWF Money Override";

        private const int ReloadEveryFrames = 60;   // ~1s at 60 fps
        private const int ApplyEveryFrames = 180;   // ~3s at 60 fps
        private const string DefaultTarget = "1000000";

        private Type _moneyType;
        private PropertyInfo _balanceMantissa;
        private PropertyInfo _balanceExponent;

        private double _target;
        private int _frame;
        private bool _announced;

        private static string TargetFile
        {
            get { return Path.Combine(Paths.PluginPath, "money_target.txt"); }
        }

        private void Start()
        {
            Logger.LogInfo(PluginName + " loaded. Target file: " + TargetFile);
            ReadTarget();
        }

        private void Update()
        {
            _frame++;

            if (Input.GetKeyDown(KeyCode.F9))
            {
                Toggle();
            }

            if (_frame % ReloadEveryFrames == 0)
            {
                ReadTarget();
            }

            if (_target <= 0.0)
            {
                _announced = false;
                return;
            }

            if (_frame % ApplyEveryFrames != 0)
            {
                return;
            }

            try
            {
                Apply();
            }
            catch (Exception e)
            {
                Logger.LogError("Apply failed: " + e);
            }
        }

        /// <summary>Read the requested balance from money_target.txt.</summary>
        private void ReadTarget()
        {
            try
            {
                if (!File.Exists(TargetFile))
                {
                    _target = 0.0;
                    return;
                }

                string raw = File.ReadAllText(TargetFile).Trim().ToLowerInvariant();
                if (raw.Length == 0 || raw == "off" || raw == "0")
                {
                    _target = 0.0;
                    return;
                }

                double value;
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0.0)
                {
                    _target = value;
                }
                else
                {
                    Logger.LogWarning("money_target.txt is not a valid positive number: " + raw);
                    _target = 0.0;
                }
            }
            catch (Exception e)
            {
                Logger.LogWarning("Could not read money_target.txt: " + e.Message);
                _target = 0.0;
            }
        }

        private void Toggle()
        {
            try
            {
                if (_target > 0.0)
                {
                    File.WriteAllText(TargetFile, "0");
                    _target = 0.0;
                    Logger.LogInfo("Disabled via F9.");
                }
                else
                {
                    File.WriteAllText(TargetFile, DefaultTarget);
                    _target = double.Parse(DefaultTarget, CultureInfo.InvariantCulture);
                    Logger.LogInfo("Enabled via F9 (" + DefaultTarget + ").");
                }
            }
            catch (Exception e)
            {
                Logger.LogWarning("Toggle failed: " + e.Message);
            }
        }

        private void Apply()
        {
            if (_moneyType == null)
            {
                ResolveType();
                if (_moneyType == null)
                {
                    return;
                }
            }

            // Inactive instances are skipped by FindObjectsOfType, so use the unfiltered variant.
            UnityEngine.Object[] instances = Resources.FindObjectsOfTypeAll(_moneyType);
            if (instances == null || instances.Length == 0)
            {
                return; // No lobby yet.
            }

            double value = _target;
            int exponent = (int)Math.Floor(Math.Log10(value));
            double mantissa = value / Math.Pow(10.0, exponent);

            int written = 0;
            foreach (UnityEngine.Object instance in instances)
            {
                if (instance == null)
                {
                    continue;
                }

                _balanceMantissa.SetValue(instance, mantissa, null);
                _balanceExponent.SetValue(instance, (long)exponent, null);
                written++;
            }

            if (written > 0 && !_announced)
            {
                _announced = true;
                Logger.LogInfo("Balance set to " + value.ToString("0.###", CultureInfo.InvariantCulture) + ".");
            }
        }

        private void ResolveType()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = null;
                try
                {
                    type = assembly.GetType("MoneyManager");
                }
                catch
                {
                    // Some dynamic assemblies throw here; ignore them.
                }

                if (type == null)
                {
                    continue;
                }

                PropertyInfo mantissa = type.GetProperty("Network_balanceM", BindingFlags.Public | BindingFlags.Instance);
                PropertyInfo exponent = type.GetProperty("Network_balanceE", BindingFlags.Public | BindingFlags.Instance);
                if (mantissa == null || exponent == null)
                {
                    continue;
                }

                _moneyType = type;
                _balanceMantissa = mantissa;
                _balanceExponent = exponent;
                Logger.LogInfo("Found " + type.FullName + " in " + assembly.GetName().Name + ".");
                return;
            }

            Logger.LogWarning("MoneyManager was not found in any loaded assembly. Is this the right game?");
        }
    }
}
