using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     CRI Atom Craft のワークユニットから、VoiceのCueと波形ファイルの対応を読む。
    /// </summary>
    internal static class CriVoiceCueReader
    {
        /// <summary>
        ///     条件に合うCueの波形を、ワークユニットに並ぶ順で返す。
        /// </summary>
        /// <param name="workUnitPath"> ワークユニット（.atmcunit）の絶対パス。 </param>
        /// <param name="isTargetCue"> 対象にするCue名かを返す条件。 </param>
        /// <returns> Cueと波形ファイルの組の一覧。 </returns>
        public static List<VoiceCueWaveform> Read(string workUnitPath, Predicate<string> isTargetCue)
        {
            string materialRoot = Path.Combine(Path.GetDirectoryName(workUnitPath), MATERIAL_FOLDER_NAME);
            List<VoiceCueWaveform> waveforms = new();

            foreach (XElement cue in FindOrcas(XDocument.Load(workUnitPath).Root, CUE_TYPE_SUFFIX))
            {
                string cueName = (string)cue.Attribute(NAME_ATTRIBUTE);
                if (string.IsNullOrEmpty(cueName) || !isTargetCue(cueName))
                {
                    continue;
                }

                foreach (XElement waveform in FindOrcas(cue, WAVEFORM_TYPE_SUFFIX))
                {
                    string link = (string)waveform.Attribute(LINK_ATTRIBUTE);
                    waveforms.Add(new VoiceCueWaveform(cueName, ResolveWaveFilePath(materialRoot, cueName, link)));
                }
            }

            return waveforms;
        }

        private const string MATERIAL_FOLDER_NAME = "Materials";
        private const string MATERIAL_LINK_MARKER = "/MaterialRootFolder/";
        private const string ELEMENT_NAME = "Orca";
        private const string NAME_ATTRIBUTE = "OrcaName";
        private const string TYPE_ATTRIBUTE = "OrcaType";
        private const string LINK_ATTRIBUTE = "LinkWaveform";
        private const string CUE_TYPE_SUFFIX = ".AcOoCueSynthCue";
        private const string WAVEFORM_TYPE_SUFFIX = ".AcOoCueSynthWaveform";

        /// <summary>
        ///     指定した種類の要素を、子孫から探す。
        /// </summary>
        private static IEnumerable<XElement> FindOrcas(XElement root, string typeSuffix)
        {
            return root.Descendants(ELEMENT_NAME).Where(element =>
                ((string)element.Attribute(TYPE_ATTRIBUTE))?.EndsWith(typeSuffix, StringComparison.Ordinal) == true);
        }

        /// <summary>
        ///     Atom Craft 内の素材の参照を、波形ファイルの絶対パスにする。
        /// </summary>
        private static string ResolveWaveFilePath(string materialRoot, string cueName, string link)
        {
            int markerIndex = link?.IndexOf(MATERIAL_LINK_MARKER, StringComparison.Ordinal) ?? -1;
            if (markerIndex < 0)
            {
                throw new InvalidDataException($"{cueName} の波形の参照を読めません: {link}");
            }

            string relativePath = link.Substring(markerIndex + MATERIAL_LINK_MARKER.Length);
            return Path.GetFullPath(Path.Combine(materialRoot, relativePath));
        }
    }
}
