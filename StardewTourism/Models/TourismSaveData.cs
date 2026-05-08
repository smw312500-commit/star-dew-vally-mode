using System.Collections.Generic;

namespace StardewTourism.Models;

public sealed class TourismSaveData
{
    public bool TourismUnlocked = false;
    public bool IntroLetterSent = false;
    public bool RobinRepairFollowUpPending = false;
    public bool RobinRepairLetterSent = false;
    public bool RobinRepairQuestAdded = false;
    public bool RobinRepairConversationCompleted = false;
    public bool BusStopRepairCompleted = false;
    public bool BusStopRepairQuestAdded = false;
    public int BusStopBundleWoodDelivered = 0;
    public int BusStopBundleStoneDelivered = 0;
    public int BusStopBundleIronDelivered = 0;
    public int BusStopBundleHardwoodDelivered = 0;
    public int BusStopBundleCoffeeDelivered = 0;
    public int BusStopBundleBreadDelivered = 0;
    public bool RailroadRepairCompleted = false;
    public bool RailroadRepairQuestAdded = false;
    public bool DockRepairCompleted = false;
    public bool DockRepairQuestAdded = false;
    public bool TalkToLewisQuestAdded = false;
    public bool LewisPermitConversationStarted = false;
    public bool PersuasionQuestAdded = false;
    public int TourismReputation = 0;
    public string RouteType = "None";
    public HashSet<string> SeenPostPermitResidentReactionNpcNames = new();
}
