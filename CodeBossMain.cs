using BTD_Mod_Helper;
using MelonLoader;

[assembly: MelonInfo(typeof(CodeBoss.CodeBossMain), CodeBoss.ModHelperData.Name, CodeBoss.ModHelperData.Version, CodeBoss.ModHelperData.RepoOwner)]
[assembly: MelonGame("Ninja Kiwi", "BloonsTD6")]

namespace CodeBoss;

public class CodeBossMain : BloonsTD6Mod
{
    public override void OnApplicationStart()
    {
        ModHelper.Msg<CodeBossMain>("Mattcy's code boss loaded!");
    }
}
