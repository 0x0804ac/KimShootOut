using System;
using System.Collections.Generic;

#if RESOURCE_METADATA_ADDRESSABLES
using UnityEditor.AddressableAssets;
#endif

namespace ResourceMetadataTool.Editor
{
    internal static class AddressableGroups
    {
        internal static bool GetAvailable()
        {
#if RESOURCE_METADATA_ADDRESSABLES
            return true;
#else
            return false;
#endif
        }

        internal static List<string> GroupChoices()
        {
            var choices = new List<string> { "" };
#if RESOURCE_METADATA_ADDRESSABLES
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(false);
            if (settings != null)
            {
                foreach (var group in settings.groups)
                {
                    if (group != null && !group.ReadOnly) choices.Add(group.Name);
                }
                choices.Sort(1, choices.Count - 1, StringComparer.Ordinal);
            }
#endif
            return choices;
        }

        internal static string CurrentGroup(string guid)
        {
#if RESOURCE_METADATA_ADDRESSABLES
            return AddressableAssetSettingsDefaultObject.GetSettings(false)?.FindAssetEntry(guid, true)?.parentGroup?.Name;
#else
            return null;
#endif
        }
    }
}
