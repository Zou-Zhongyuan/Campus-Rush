using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    static readonly string[] ChallengeBriefs={
        "Families at D1 need two parcels together. Save your express rider for the longer hostel run, then split up the second wave.",
        "Two exam sittings release orders across A1, A2 and A3. The urgent block changes between waves. Compare both stop orders before sending."
    };
    readonly string[] challengeTitles=new string[2];
    readonly int[] challengeCounts=new int[2];
    string ChallengeKey(int index) => careerPrefix+"challenge."+index;

}
