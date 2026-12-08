using SiggiUSTools;
using UdonSharp;

// The test scene's language selector (PLAN.md 16.11a): one button per language pack the package ships, each sending
// _Set_<code> (the pack's code with '-' as '_') to this behaviour, which switches every I18n in the scene to that
// language for the local player. A testing tool, not part of the package.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class LanguageSelector : UdonSharpBehaviour {
    // Any I18n in the scene: SetLanguageGlobally goes through the scene's main I18n to all of them. Left unset, as
    // every I18n field here: the I18n sanity check fills it with the closest one.
    public I18n i18n;

    public void _Set_en() { SetLanguage("en"); }
    public void _Set_de() { SetLanguage("de"); }
    public void _Set_es() { SetLanguage("es"); }
    public void _Set_fr() { SetLanguage("fr"); }
    public void _Set_id() { SetLanguage("id"); }
    public void _Set_is() { SetLanguage("is"); }
    public void _Set_it() { SetLanguage("it"); }
    public void _Set_ja() { SetLanguage("ja"); }
    public void _Set_ko() { SetLanguage("ko"); }
    public void _Set_pl() { SetLanguage("pl"); }
    public void _Set_pt_BR() { SetLanguage("pt-BR"); }
    public void _Set_ru() { SetLanguage("ru"); }
    public void _Set_th() { SetLanguage("th"); }
    public void _Set_tok() { SetLanguage("tok"); }
    public void _Set_uk() { SetLanguage("uk"); }
    public void _Set_zh_CN() { SetLanguage("zh-CN"); }
    public void _Set_zh_HK() { SetLanguage("zh-HK"); }

    // Every I18n that has a pack for the code switches to it; one without (e.g. the world's own test I18n, which has
    // only x-chess-test) keeps its language, so the result is not checked.
    void SetLanguage(string code) {
        if (i18n == null) {
            UnityEngine.Debug.LogError("[LanguageSelector] no I18n");
            return;
        }
        i18n.SetLanguageGlobally(code);
    }
}
