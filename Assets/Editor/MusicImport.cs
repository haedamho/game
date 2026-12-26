// 긴 음악은 통째로 풀어 두지 않고 틀면서 읽는다. 휴대폰 메모리를 아끼고 처음 틀 때 멈칫하지 않게 한다.
using UnityEditor;
using UnityEngine;

namespace Haedamho.EditorTools
{
    public class MusicImport : AssetPostprocessor
    {
        public override uint GetVersion() { return 1; }
        void OnPreprocessAudio()
        {
            if (!assetPath.EndsWith("/HS/music.ogg") && !assetPath.EndsWith("/HS/seasong.ogg")) return;
            var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; a.defaultSampleSettings = s;
        }
    }
}
