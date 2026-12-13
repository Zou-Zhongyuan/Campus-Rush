using UnityEngine;

public partial class Dispatch
{
    string seedText="305";
    string EndlessKey => careerPrefix+"endless.";
    string PayoutDetail => F($"Base {simulation.baseRevenue:0.##} + tips {simulation.comboTips:0.##}");
    void BeginEndless(int seed)
    {
        Setup(2);
        demoRun=demoMode;
        simulation.StartEndless(seed);
        screen=View.Game;
    }

    void SaveEndless()
    {
        var run=simulation.endless;
        if(simulation.TotalRevenue>PlayerPrefs.GetFloat(EndlessKey+"revenue",-1))
        {
            PlayerPrefs.SetFloat(EndlessKey+"revenue",simulation.TotalRevenue);
            PlayerPrefs.SetInt(EndlessKey+"revenueSeed",run.Seed);
        }
        if(run.Wave-1>PlayerPrefs.GetInt(EndlessKey+"waves",-1))
        {
            PlayerPrefs.SetInt(EndlessKey+"waves",run.Wave-1);
            PlayerPrefs.SetInt(EndlessKey+"waveSeed",run.Seed);
        }
        PlayerPrefs.Save();
    }

}
