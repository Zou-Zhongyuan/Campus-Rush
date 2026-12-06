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

    void EndlessMenu()
    {
        GUI.Box(new Rect(280,210,560,400),GUIContent.none);
        SectionBanner(new Rect(283,213,554,72),T("Endless Rush"));
        GUI.Label(new Rect(312,302,494,52),T("Dispatch across campus. Each wave gets busier. Three late or missed orders end the run."));
        GUI.Label(new Rect(312,367,85,32),T("Seed"),orderTitle);
        seedText=GUI.TextField(new Rect(397,367,220,32),seedText,11);
        GUI.enabled=int.TryParse(seedText,out int seed);
        if(GUI.Button(new Rect(312,424,226,44),T("Start seeded run"))) BeginEndless(seed);
        GUI.enabled=true;
        if(GUI.Button(new Rect(565,424,238,44),T("Back to title"))) screen=View.Title;
        if(PlayerPrefs.HasKey(EndlessKey+"revenue"))
            GUI.Label(new Rect(312,485,490,76),
                F($"Best RM{PlayerPrefs.GetFloat(EndlessKey+"revenue"):0.##} · seed {PlayerPrefs.GetInt(EndlessKey+"revenueSeed")}\nMost waves survived {PlayerPrefs.GetInt(EndlessKey+"waves")} · seed {PlayerPrefs.GetInt(EndlessKey+"waveSeed")}"));
    }

    void EndlessResult()
    {
        var run=simulation.endless;
        GUI.Box(new Rect(280,250,560,300),GUIContent.none);
        SectionBanner(new Rect(283,253,554,72),T("Endless Rush · shift closed"));
        GUI.Label(new Rect(310,341,506,35),F($"RM{simulation.TotalRevenue:0.##}   ·   {PayoutDetail}"),sectionLabel);
        GUI.Label(new Rect(310,394,506,36),F($"{run.Wave-1} waves survived   ·   Seed {run.Seed}   ·   Combo ×{simulation.streak}"));
        if(GUI.Button(new Rect(310,462,240,44),T("Replay seed"))) BeginEndless(run.Seed);
        if(GUI.Button(new Rect(568,462,240,44),T("Endless records"))) screen=View.Endless;
    }
}
