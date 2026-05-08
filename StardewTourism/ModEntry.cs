using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewTourism.Menus;
using StardewTourism.Models;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Quests;

namespace StardewTourism;

public sealed class ModEntry : Mod
{
    private const string SaveDataKey = "tourism-save-data";
    private const string IntroLetterId = "StardewTourism.IntroLetter";
    private const string RobinRepairLetterId = "StardewTourism.RobinRepairLetter";
    private const string TalkToLewisQuestId = "MyName.StardewTourism.TalkToLewis";
    private const string PersuadeLewisQuestId = "MyName.StardewTourism.PersuadeLewis";
    private const string RobinRepairQuestId = "MyName.StardewTourism.RobinRepair";
    private const string BusStopRepairQuestId = "MyName.StardewTourism.BusStopRepair";
    private const string DockRepairQuestId = "MyName.StardewTourism.DockRepair";
    private const string RailroadRepairQuestId = "MyName.StardewTourism.RailroadRepair";
    private const string LewisPermitReviewResponse = "review";
    private const string LewisPermitIncomeResponse = "income";
    private const string LewisPermitLeaveResponse = "leave";
    private const string LuckyPurpleShortsItemId = "(O)789";
    private const int LewisShortsReactionDelayTicks = 60;
    private const int LewisShortsReactionAnimationDuration = 1000;
    private const float BusStopDonationButtonMaxDistance = 2.5f;
    private static readonly Point BusStopDonationButtonTile = new(22, 10);
    private static readonly string[] JojaCompletionFlags =
    {
        "JojaMember",
        "jojaPantry",
        "jojaCraftsRoom",
        "jojaFishTank",
        "jojaBoilerRoom",
        "jojaVault"
    };

    private TourismSaveData saveData = new();
    private bool showLewisPermitChoicesAfterDialogue;
    private bool isLewisShortsReactionPending;
    private int pendingLewisShortsReactionTicks;
    private NPC? pendingLewisShortsReactionNpc;
    private Texture2D? busStopDonationButtonTexture;

    public override void Entry(IModHelper helper)
    {
        this.Monitor.Log("[StardewTourism] Mod loaded.", LogLevel.Info);

        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.Saving += this.OnSaving;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;

        helper.ConsoleCommands.Add("tourism_status", "Show Stardew Tourism debug status.", this.OnTourismStatusCommand);
        helper.ConsoleCommands.Add("tourism_lewis", "Force-start the Lewis tourism permit conversation.", this.OnTourismLewisCommand);
        helper.ConsoleCommands.Add("tourism_letter", "Add the tourism intro letter to today's mailbox.", this.OnTourismLetterCommand);
        helper.ConsoleCommands.Add("tourism_robin", "Add Robin's bus stop repair letter to today's mailbox.", this.OnTourismRobinCommand);
        helper.ConsoleCommands.Add("tourism_busstop", "Open the bus stop repair donation menu.", this.OnTourismBusStopCommand);
        helper.ConsoleCommands.Add("tourism_reset", "Reset Stardew Tourism intro test state for the current save.", this.OnTourismResetCommand);
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo("Data/Mail"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[IntroLetterId] =
                    "자네도 그 소식을 들었겠지.^외지 사람들이 펠리컨 타운을 관광지로 보고 있다더군.^^공기가 좋다느니, 풍경이 평화롭다느니... 듣기에는 좋지만, 문제는 그 다음일세.^^마을회관도, 낡은 도로도, 버스 정류장부터 광장까지 전부 사람들의 눈에 들어오겠지. 우리 마을은 아직 외부에 보여줄 준비가 되어 있지 않네.^^관광 시범사업에 관한 이야기는 조용히 검토해 보겠네.^   - 루이스[#]관광 시범사업 소식";
            });
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[RobinRepairLetterId] =
                    "농장주님, 루이스 시장님한테 관광 시범사업 이야기는 들었어요.^사람들이 마을에 들어오기 전에 버스정류장부터 손봐야겠어요. 낡은 정류장 그대로는 첫인상이 별로 좋지 않을 테니까요.^^버스정류장에 임시 납품함을 하나 놓아둘게요. 목재와 석재, 간단한 간식 재료까지 모이면 바로 보수 작업을 시작하겠습니다.^   - 로빈#]보수작업 안내";
            });
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[RobinRepairLetterId] =
                    "루이스가 이제부터 너가 조합장이라고 하던데, 농부에서 조합장님이 되셨어~~^^아무튼 관광객 받기 위해선 교통 인프라 보수가 우선이야. 시간 있으면 나를 찾아와!^   - 로빈#]보수작업 안내";
            });
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/Quests"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[TalkToLewisQuestId] = "Basic/관광?/루이스가 관광 시범사업에 대해 할 말이 있는 것 같다./루이스와 대화하자./-1/-1/0/-1/false";
                data[PersuadeLewisQuestId] = "Basic/설득/루이스는 아직 관광 시범사업을 허가할 생각이 없어 보인다./루이스의 약점을 찾아보자./-1/-1/0/-1/false";
            });
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[RobinRepairQuestId] = "Basic/보수작업/로빈이 관광객을 맞기 전에 버스정류장을 손봐야 한다고 했다./버스정류장의 납품함에 보수 재료를 넣자./-1/-1/0/-1/false";
            });
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/Quests"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[RobinRepairQuestId] = "Basic/보수작업1/로빈이 교통 인프라 보수에 대해 할 말이 있는 것 같다./로빈과 대화하자./-1/-1/0/-1/false";
                data[BusStopRepairQuestId] = "Basic/버스정류장을 보수하자/버스정류장 보수를 위해 재료를 준비해야 한다./버스정류장의 납품함에 보수 재료를 넣자./-1/-1/0/-1/false";
                data[DockRepairQuestId] = "Basic/선착장을 보수하자/선착장 보수를 위해 재료를 준비해야 한다./선착장 보수 재료를 준비하자./-1/-1/0/-1/false";
                data[RailroadRepairQuestId] = "Basic/기차역을 보수하자/기차역 보수를 위해 재료를 준비해야 한다./기차역 보수 재료를 준비하자./-1/-1/0/-1/false";
            });
        }
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.saveData = this.Helper.Data.ReadSaveData<TourismSaveData>(SaveDataKey) ?? new TourismSaveData();
        this.SyncIntroLetterState();
        bool shouldSendRobinMigrationLetter = this.ShouldSendRobinRepairMigrationLetter();
        this.SyncRobinRepairState();
        this.SyncInfrastructureRepairQuestState();
        this.TryAddIntroLetterToMailbox("save loaded");
        if (shouldSendRobinMigrationLetter)
            this.TryAddRobinRepairLetterToMailbox("save migration");

        this.Monitor.Log(
            $"[StardewTourism] Save data loaded: TourismUnlocked={this.saveData.TourismUnlocked}, IntroLetterSent={this.saveData.IntroLetterSent}, LewisPermitConversationStarted={this.saveData.LewisPermitConversationStarted}, RobinRepairLetterSent={this.saveData.RobinRepairLetterSent}, TourismReputation={this.saveData.TourismReputation}, RouteType={this.saveData.RouteType}",
            LogLevel.Info
        );
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !this.IsActionInput(e.Button) || Game1.activeClickableMenu is not null)
            return;

        if (this.TryHandleBusStopDonationButton(e.Button, e.Cursor))
        {
            this.Helper.Input.Suppress(e.Button);
            return;
        }

        NPC? robin = this.GetRobinInInteractionRange();
        if (robin is not null && this.ShouldStartRobinRepairConversation())
        {
            this.Helper.Input.Suppress(e.Button);
            this.StartRobinRepairConversation(robin);
            return;
        }

        NPC? lewis = this.GetLewisInInteractionRange();
        if (lewis is null)
            return;

        if (this.isLewisShortsReactionPending)
        {
            this.Helper.Input.Suppress(e.Button);
            return;
        }

        if (this.ShouldReactToLuckyPurpleShorts())
        {
            this.Helper.Input.Suppress(e.Button);
            this.ReactToLuckyPurpleShorts(lewis);
            return;
        }

        if (this.saveData.LewisPermitConversationStarted && !this.saveData.TourismUnlocked)
        {
            this.Helper.Input.Suppress(e.Button);
            this.ShowHudDebug("루이스의 약점을 찾아보자. 보라색 반바지를 들고 다시 말을 걸자.");
            return;
        }

        if (!this.ShouldStartLewisPermitConversation())
        {
            string skipReason = this.GetLewisConversationSkipReason();
            this.Monitor.Log(
                $"[StardewTourism] Lewis interaction skipped: {skipReason}",
                LogLevel.Debug
            );
            this.ShowHudDebug(skipReason);
            return;
        }

        this.Helper.Input.Suppress(e.Button);
        this.StartLewisPermitConversation();
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!this.ShouldShowBusStopDonationButton())
            return;

        Texture2D texture = this.busStopDonationButtonTexture ??= this.Helper.ModContent.Load<Texture2D>("assets/ButtonIcon.png");
        Vector2 worldPosition = new Vector2(BusStopDonationButtonTile.X * Game1.tileSize, BusStopDonationButtonTile.Y * Game1.tileSize);
        Vector2 screenPosition = Game1.GlobalToLocal(Game1.viewport, worldPosition);
        screenPosition += new Vector2((Game1.tileSize - texture.Width) / 2f, (Game1.tileSize - texture.Height) / 2f);

        e.SpriteBatch.Draw(texture, screenPosition, Color.White);
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (!this.showLewisPermitChoicesAfterDialogue || e.NewMenu is not null)
            return;

        this.showLewisPermitChoicesAfterDialogue = false;
        this.ShowLewisPermitChoices();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !this.isLewisShortsReactionPending || Game1.activeClickableMenu is not null)
            return;

        if (this.pendingLewisShortsReactionTicks > 0)
        {
            this.pendingLewisShortsReactionTicks--;
            return;
        }

        this.isLewisShortsReactionPending = false;
        this.ShowLewisShortsReactionDialogue();
        this.pendingLewisShortsReactionNpc = null;
    }

    private bool TryHandleBusStopDonationButton(SButton button, ICursorPosition cursor)
    {
        if (!this.ShouldShowBusStopDonationButton())
            return false;

        Vector2 clickedTile = cursor.Tile;
        if ((int)clickedTile.X != BusStopDonationButtonTile.X || (int)clickedTile.Y != BusStopDonationButtonTile.Y)
            return false;

        if (Vector2.Distance(Game1.player.Tile, BusStopDonationButtonTile.ToVector2()) > BusStopDonationButtonMaxDistance)
        {
            this.ShowHudDebug("버스정류장 납품함에 조금 더 가까이 가야 합니다.");
            return true;
        }

        this.OpenBusStopDonationMenu();
        return true;
    }

    private bool ShouldShowBusStopDonationButton()
    {
        return
            Context.IsWorldReady
            && Game1.currentLocation?.Name == "BusStop"
            && this.saveData.TourismUnlocked
            && this.saveData.RobinRepairConversationCompleted
            && this.saveData.BusStopRepairQuestAdded
            && !this.saveData.BusStopRepairCompleted;
    }

    private void OpenBusStopDonationMenu()
    {
        Game1.activeClickableMenu = new BusStopRepairMenu(this.Helper, this.saveData, this.SaveTourismDataNow, this.CompleteBusStopRepairQuest);
        Game1.playSound("shwip");
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.SyncIntroLetterState();
        this.SyncRobinRepairState();
        this.SyncInfrastructureRepairQuestState();
        this.TryAddIntroLetterToMailbox("day started");
        this.TryAddRobinRepairLetterToMailbox("day started");
    }

    private void TryAddIntroLetterToMailbox(string reason)
    {
        if (!this.ShouldSendIntroLetter())
            return;

        if (!Game1.mailbox.Contains(IntroLetterId))
            Game1.mailbox.Add(IntroLetterId);

        this.saveData.IntroLetterSent = true;
        this.AddTalkToLewisQuestIfNeeded();

        this.Monitor.Log($"[StardewTourism] Tourism intro letter added to today's mailbox ({reason}).", LogLevel.Info);
    }

    private void TryAddRobinRepairLetterToMailbox(string reason)
    {
        if (!this.ShouldSendRobinRepairLetter())
            return;

        if (!Game1.mailbox.Contains(RobinRepairLetterId))
            Game1.mailbox.Add(RobinRepairLetterId);

        this.saveData.RobinRepairFollowUpPending = false;
        this.saveData.RobinRepairLetterSent = true;
        this.AddRobinRepairQuestIfNeeded();

        this.Monitor.Log($"[StardewTourism] Robin repair letter added to today's mailbox ({reason}).", LogLevel.Info);
    }

    private void OnSaving(object? sender, SavingEventArgs e)
    {
        this.SaveTourismDataNow();
    }

    private void SaveTourismDataNow()
    {
        this.Helper.Data.WriteSaveData(SaveDataKey, this.saveData);
    }

    private bool ShouldSendIntroLetter()
    {
        return
            !this.saveData.TourismUnlocked
            && !this.HasIntroLetterInGameState()
            && Game1.year >= 3
            && Game1.currentSeason == "spring"
            && Game1.dayOfMonth >= 1
            && this.HasCompletedCommunityCenterOrJoja();
    }

    private bool ShouldSendRobinRepairLetter()
    {
        return
            this.saveData.TourismUnlocked
            && !this.saveData.BusStopRepairCompleted
            && !this.saveData.RobinRepairConversationCompleted
            && this.saveData.RobinRepairFollowUpPending
            && !this.HasRobinRepairLetterInGameState();
    }

    private bool ShouldSendRobinRepairMigrationLetter()
    {
        return
            this.saveData.TourismUnlocked
            && !this.saveData.BusStopRepairCompleted
            && !this.saveData.RobinRepairConversationCompleted
            && !this.saveData.RobinRepairFollowUpPending
            && !this.saveData.RobinRepairLetterSent
            && !this.HasRobinRepairLetterInGameState();
    }

    private bool ShouldStartLewisPermitConversation()
    {
        return
            this.IsTourismIntroEligible()
            && !this.saveData.TourismUnlocked
            && !this.saveData.LewisPermitConversationStarted
            && (this.HasIntroLetterInGameState() || this.saveData.IntroLetterSent);
    }

    private string GetLewisConversationSkipReason()
    {
        if (this.saveData.TourismUnlocked)
            return "이미 관광 시범사업이 열렸습니다.";

        if (Game1.year < 3)
            return "아직 3년차가 아닙니다.";

        if (Game1.currentSeason != "spring")
            return "관광 도입 편지는 3년차 봄 이후에 시작됩니다.";

        if (!this.HasCompletedCommunityCenterOrJoja())
            return "마을회관 또는 조자 루트 완료 조건이 없습니다.";

        if (!this.HasIntroLetterInGameState() && !this.saveData.IntroLetterSent)
            return "관광 편지를 먼저 확인해야 합니다.";

        return "아직 관광 대화 조건이 준비되지 않았습니다.";
    }

    private bool ShouldReactToLuckyPurpleShorts()
    {
        return
            this.IsTourismIntroEligible()
            && !this.saveData.TourismUnlocked
            && this.saveData.LewisPermitConversationStarted
            && this.IsHoldingLuckyPurpleShorts();
    }

    private bool IsTourismIntroEligible()
    {
        return
            Game1.year >= 3
            && Game1.currentSeason == "spring"
            && Game1.dayOfMonth >= 1
            && this.HasCompletedCommunityCenterOrJoja();
    }

    private bool IsActionInput(SButton button)
    {
        return
            button.IsActionButton()
            || button is SButton.MouseRight
                or SButton.ControllerA
                or SButton.ControllerX;
    }

    private NPC? GetLewisInInteractionRange()
    {
        Vector2 playerTile = Game1.player.Tile;

        return Game1.currentLocation.characters
            .FirstOrDefault(npc => npc.Name == "Lewis" && Vector2.Distance(playerTile, npc.Tile) <= 4f);
    }

    private NPC? GetRobinInInteractionRange()
    {
        Vector2 playerTile = Game1.player.Tile;

        return Game1.currentLocation.characters
            .FirstOrDefault(npc => npc.Name == "Robin" && Vector2.Distance(playerTile, npc.Tile) <= 4f);
    }

    private void SyncIntroLetterState()
    {
        if (this.HasIntroLetterInGameState())
        {
            this.saveData.IntroLetterSent = true;
            this.AddTalkToLewisQuestIfNeeded();
        }
    }

    private void SyncRobinRepairState()
    {
        if (!this.saveData.TourismUnlocked || this.saveData.BusStopRepairCompleted || this.saveData.RobinRepairConversationCompleted)
            return;

        if (this.HasRobinRepairLetterInGameState())
        {
            this.saveData.RobinRepairFollowUpPending = false;
            this.saveData.RobinRepairLetterSent = true;
            this.AddRobinRepairQuestIfNeeded();
            return;
        }

        this.saveData.RobinRepairFollowUpPending = true;
    }

    private bool HasIntroLetterInGameState()
    {
        return
            Game1.mailbox.Contains(IntroLetterId)
            || Game1.player.mailReceived.Contains(IntroLetterId)
            || Game1.MasterPlayer.mailReceived.Contains(IntroLetterId);
    }

    private bool HasRobinRepairLetterInGameState()
    {
        return
            Game1.mailbox.Contains(RobinRepairLetterId)
            || Game1.player.mailReceived.Contains(RobinRepairLetterId)
            || Game1.MasterPlayer.mailReceived.Contains(RobinRepairLetterId);
    }

    private bool HasRobinRepairStarted()
    {
        return
            this.saveData.RobinRepairLetterSent
            || this.saveData.RobinRepairQuestAdded
            || this.HasRobinRepairLetterInGameState();
    }

    private bool ShouldStartRobinRepairConversation()
    {
        return
            this.saveData.TourismUnlocked
            && this.HasRobinRepairStarted()
            && this.saveData.RobinRepairQuestAdded
            && !this.saveData.RobinRepairConversationCompleted;
    }

    private void StartLewisPermitConversation()
    {
        this.saveData.LewisPermitConversationStarted = true;
        this.saveData.IntroLetterSent = true;
        this.AddIntroLetterToReadMailIfNeeded();
        this.ReplaceTalkQuestWithPersuasionQuest();

        this.DrawLewisDialogue(
            "StardewTourism/Lewis/PermitIntro",
            "자네도 그 소식을 들었겠지.^주주시티 사람들이 펠리컨 타운을 관광지로 보고 있다더군.^^" +
            "공기가 좋다느니, 풍경이 평화롭다느니... 듣기에는 좋지만, 문제는 그 다음일세.^^" +
            "그 사람들은 마을회관도 볼 테고, 낡은 도로도 볼 테고, 버스 정류장부터 광장까지 전부 평가하겠지.^^" +
            "솔직히 말해, 우리 마을은 아직 외부에 보여줄 준비가 되어 있지 않네.^^" +
            "마을회관도 이제야 제 모습을 찾았네. 하지만 사람들은 복원된 모습보다, 왜 그렇게 오래 방치됐는지를 먼저 묻겠지.^^" +
            "그러니 관광 시범사업은 아직 이르네. 나는 시장으로서 신중해야 해.^^" +
            "허가서? 아직 검토할 단계가 아니네.^^" +
            "마을의 품격과 질서를 위해서라도, 이 문제는 당분간 조용히 덮어두는 게 좋겠어."
        );

        this.showLewisPermitChoicesAfterDialogue = true;
    }

    private void ShowLewisPermitChoices()
    {
        Response[] responses =
        {
            new(LewisPermitReviewResponse, "관광 시범사업 허가서를 검토해 주세요."),
            new(LewisPermitIncomeResponse, "마을에도 새로운 수입원이 필요합니다."),
            new(LewisPermitLeaveResponse, "일단 물러난다.")
        };

        Game1.currentLocation.createQuestionDialogue("루이스는 허가서 이야기를 피하려 한다.", responses, this.OnLewisPermitAnswer);
    }

    private void OnLewisPermitAnswer(Farmer who, string answer)
    {
        switch (answer)
        {
            case LewisPermitReviewResponse:
                this.DrawLewisDialogue(
                    "StardewTourism/Lewis/PermitReview",
                    "검토는 하겠네.^시장으로서 모든 제안은 공정하게 검토해야 하니까." +
                    "다만 절차라는 게 있지. 위원회도 필요하고, 예산도 필요하고, 주민 의견도 들어야 하네.^^" +
                    "그러니 지금 당장 허가서를 내주는 건 어렵겠군."
                );
                this.showLewisPermitChoicesAfterDialogue = true;
                break;

            case LewisPermitIncomeResponse:
                this.DrawLewisDialogue(
                    "StardewTourism/Lewis/PermitIncome",
                    "수입원이 필요하다는 건 나도 알고 있네.^^" +
                    "하지만 돈이 된다고 해서 모든 걸 열어젖힐 순 없어. 관광객은 돈을 쓰고 떠나지만, 소문은 남기고 가네.^^" +
                    "작은 마을은 소문 하나로도 오래 시끄러워질 수 있어."
                );
                this.showLewisPermitChoicesAfterDialogue = true;
                break;

            case LewisPermitLeaveResponse:
                this.DrawLewisDialogue("StardewTourism/Lewis/PermitLeave", "그래, 신중하게 생각해 보게.");
                break;
        }
    }

    private void ReactToLuckyPurpleShorts(NPC lewis)
    {
        this.PlayLewisShortsReactionAnimation(lewis);
        this.isLewisShortsReactionPending = true;
        this.pendingLewisShortsReactionTicks = LewisShortsReactionDelayTicks;
        this.pendingLewisShortsReactionNpc = lewis;
    }

    private void ShowLewisShortsReactionDialogue()
    {
        this.DrawLewisDialogue(
            "StardewTourism/Lewis/ShortsReaction",
            "보라색 행운이라고?" +
            "그걸 왜 자네가!!" +
            "원하는 게 허가서였나?^^" +
            "허가서는 내일 아침에 처리 될 거네.",
            "$a",
            this.pendingLewisShortsReactionNpc
        );
        this.UnlockTourismFromLewis();
    }

    private void DrawLewisDialogue(string translationKey, string dialogueText, string emotionToken = "", NPC? speaker = null)
    {
        NPC? lewis = speaker ?? this.GetLewisInInteractionRange();
        if (lewis is null)
        {
            Game1.drawObjectDialogue(dialogueText);
            return;
        }

        Game1.DrawDialogue(new Dialogue(lewis, translationKey, $"{emotionToken}{dialogueText}"));
    }

    private void StartRobinRepairConversation(NPC robin)
    {
        Game1.DrawDialogue(new Dialogue(
            robin,
            "StardewTourism/Robin/RepairIntro",
            "우리마을 보수 할 곳은 선착장, 버스정류장, 기차역이야. 3곳에 재료를 준비해주면 내가 보수 작업을 해둘게!!"
        ));

        this.RemoveQuest(RobinRepairQuestId);
        this.saveData.RobinRepairQuestAdded = false;
        this.saveData.RobinRepairConversationCompleted = true;
        this.AddInfrastructureRepairQuests();
        this.SaveTourismDataNow();
        this.ShowHudDebug("보수작업1 완료");
    }

    private void PlayLewisShortsReactionAnimation(NPC lewis)
    {
        GameLocation location = lewis.currentLocation ?? Game1.currentLocation;

        lewis.faceTowardFarmerForPeriod(LewisShortsReactionAnimationDuration, 3, faceAway: false, Game1.player);
        lewis.jump();
        lewis.Sprite.ClearAnimation();
        lewis.Sprite.AddFrame(new FarmerSprite.AnimationFrame(26, LewisShortsReactionAnimationDuration, secondaryArm: false, flip: false, delegate
        {
            lewis.doEmote(12);
        }, behaviorAtEndOfFrame: true));
        lewis.Sprite.loop = false;
        lewis.shakeTimer = LewisShortsReactionAnimationDuration;
        location.playSound("batScreech");
    }

    private void UnlockTourismFromLewis()
    {
        this.saveData.TourismUnlocked = true;
        this.saveData.TourismReputation = 0;
        this.saveData.RouteType = "CommunityCenter";
        this.saveData.RobinRepairFollowUpPending = true;
        this.RemoveQuest(PersuadeLewisQuestId);

        this.Monitor.Log("[StardewTourism] Tourism unlocked through Lewis permit conversation.", LogLevel.Info);
    }

    private void AddTalkToLewisQuestIfNeeded()
    {
        if (this.saveData.TalkToLewisQuestAdded || this.saveData.LewisPermitConversationStarted || this.saveData.TourismUnlocked)
            return;

        if (!this.HasQuest(TalkToLewisQuestId))
            Game1.player.addQuest(TalkToLewisQuestId);

        this.saveData.TalkToLewisQuestAdded = true;
        this.ShowHudDebug("새 퀘스트: 관광?");
    }

    private void ReplaceTalkQuestWithPersuasionQuest()
    {
        this.RemoveQuest(TalkToLewisQuestId);
        this.saveData.TalkToLewisQuestAdded = false;

        if (!this.HasQuest(PersuadeLewisQuestId))
            Game1.player.addQuest(PersuadeLewisQuestId);

        this.saveData.PersuasionQuestAdded = true;
        this.ShowHudDebug("퀘스트 갱신: 설득");
    }

    private void AddRobinRepairQuestIfNeeded()
    {
        if (this.saveData.RobinRepairQuestAdded || this.saveData.BusStopRepairCompleted)
            return;

        if (!this.HasQuest(RobinRepairQuestId))
            Game1.player.addQuest(RobinRepairQuestId);

        this.saveData.RobinRepairQuestAdded = true;
        this.ShowHudDebug("새로운 의뢰: 보수작업");
    }

    private void AddInfrastructureRepairQuests()
    {
        if (!this.saveData.BusStopRepairCompleted)
        {
            if (!this.HasQuest(BusStopRepairQuestId))
                Game1.player.addQuest(BusStopRepairQuestId);

            this.saveData.BusStopRepairQuestAdded = true;
        }

        if (!this.saveData.DockRepairCompleted)
        {
            if (!this.HasQuest(DockRepairQuestId))
                Game1.player.addQuest(DockRepairQuestId);

            this.saveData.DockRepairQuestAdded = true;
        }

        if (!this.saveData.RailroadRepairCompleted)
        {
            if (!this.HasQuest(RailroadRepairQuestId))
                Game1.player.addQuest(RailroadRepairQuestId);

            this.saveData.RailroadRepairQuestAdded = true;
        }

        this.ShowHudDebug("보수 의뢰 3개가 추가되었습니다.");
    }

    private void SyncInfrastructureRepairQuestState()
    {
        if (!this.saveData.TourismUnlocked || !this.saveData.RobinRepairConversationCompleted)
            return;

        if (this.saveData.BusStopRepairCompleted)
        {
            this.RemoveQuest(BusStopRepairQuestId);
            this.saveData.BusStopRepairQuestAdded = false;
        }

        if (this.saveData.DockRepairCompleted)
        {
            this.RemoveQuest(DockRepairQuestId);
            this.saveData.DockRepairQuestAdded = false;
        }

        if (this.saveData.RailroadRepairCompleted)
        {
            this.RemoveQuest(RailroadRepairQuestId);
            this.saveData.RailroadRepairQuestAdded = false;
        }

        if (
            (!this.saveData.BusStopRepairCompleted && !this.saveData.BusStopRepairQuestAdded)
            || (!this.saveData.DockRepairCompleted && !this.saveData.DockRepairQuestAdded)
            || (!this.saveData.RailroadRepairCompleted && !this.saveData.RailroadRepairQuestAdded)
        )
            this.AddInfrastructureRepairQuests();
    }

    private void CompleteBusStopRepairQuest()
    {
        this.RemoveQuest(BusStopRepairQuestId);
        this.saveData.BusStopRepairQuestAdded = false;
        this.SaveTourismDataNow();
    }

    private bool HasQuest(string questId)
    {
        return Game1.player.questLog.Any(quest => quest.id.Value == questId);
    }

    private void RemoveQuest(string questId)
    {
        Quest? quest = Game1.player.questLog.FirstOrDefault(q => q.id.Value == questId);
        if (quest is not null)
            Game1.player.questLog.Remove(quest);
    }

    private bool IsHoldingLuckyPurpleShorts()
    {
        Item? heldItem = Game1.player.CurrentItem;

        return
            heldItem is not null
            && (
                heldItem.QualifiedItemId == LuckyPurpleShortsItemId
                || heldItem.Name.Contains("Lucky Purple Shorts")
                || heldItem.DisplayName.Contains("행운의 보라색 반바지")
                || heldItem.DisplayName.Contains("보라색 반바지")
            );
    }

    private bool HasCompletedCommunityCenterOrJoja()
    {
        bool completedCommunityCenter = Game1.MasterPlayer.mailReceived.Contains("ccIsComplete");
        bool completedJoja = this.HasCompletedJojaDevelopment();

        this.Monitor.Log(
            $"[StardewTourism] Route condition checked: CommunityCenter={completedCommunityCenter}, Joja={completedJoja}",
            LogLevel.Trace
        );

        return completedCommunityCenter || completedJoja;
    }

    private bool HasCompletedJojaDevelopment()
    {
        foreach (string flag in JojaCompletionFlags)
        {
            if (!Game1.MasterPlayer.mailReceived.Contains(flag))
                return false;
        }

        return true;
    }

    private void AddIntroLetterToReadMailIfNeeded()
    {
        if (!Game1.player.mailReceived.Contains(IntroLetterId))
            Game1.player.mailReceived.Add(IntroLetterId);

        if (!Game1.MasterPlayer.mailReceived.Contains(IntroLetterId))
            Game1.MasterPlayer.mailReceived.Add(IntroLetterId);
    }

    private void OnTourismStatusCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("[StardewTourism] Load a save first.", LogLevel.Info);
            return;
        }

        this.Monitor.Log(
            $"[StardewTourism] Status: Date={Game1.year} {Game1.currentSeason} {Game1.dayOfMonth}, IntroLetterSent={this.saveData.IntroLetterSent}, IntroLetterInGame={this.HasIntroLetterInGameState()}, TourismUnlocked={this.saveData.TourismUnlocked}, RobinRepairPending={this.saveData.RobinRepairFollowUpPending}, RobinRepairLetterSent={this.saveData.RobinRepairLetterSent}, RobinRepairQuestAdded={this.saveData.RobinRepairQuestAdded}, RobinRepairConversationCompleted={this.saveData.RobinRepairConversationCompleted}, BusStopRepairQuestAdded={this.saveData.BusStopRepairQuestAdded}, DockRepairQuestAdded={this.saveData.DockRepairQuestAdded}, RailroadRepairQuestAdded={this.saveData.RailroadRepairQuestAdded}, RouteComplete={this.HasCompletedCommunityCenterOrJoja()}, LewisNearby={this.GetLewisInInteractionRange() is not null}, BusStopRepairCompleted={this.saveData.BusStopRepairCompleted}, BusStopDelivered={this.saveData.BusStopBundleWoodDelivered}/{this.saveData.BusStopBundleStoneDelivered}/{this.saveData.BusStopBundleIronDelivered}/{this.saveData.BusStopBundleHardwoodDelivered}/{this.saveData.BusStopBundleCoffeeDelivered}/{this.saveData.BusStopBundleBreadDelivered}",
            LogLevel.Info
        );
    }

    private void OnTourismLewisCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("[StardewTourism] Load a save first.", LogLevel.Info);
            return;
        }

        this.StartLewisPermitConversation();
    }

    private void OnTourismLetterCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("[StardewTourism] Load a save first.", LogLevel.Info);
            return;
        }

        if (!Game1.mailbox.Contains(IntroLetterId))
            Game1.mailbox.Add(IntroLetterId);

        this.saveData.IntroLetterSent = true;
        this.AddTalkToLewisQuestIfNeeded();
        this.Monitor.Log("[StardewTourism] Tourism intro letter added by console command.", LogLevel.Info);
    }

    private void OnTourismRobinCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("[StardewTourism] Load a save first.", LogLevel.Info);
            return;
        }

        if (!this.saveData.TourismUnlocked)
        {
            this.Monitor.Log("[StardewTourism] Unlock tourism before sending Robin's repair letter.", LogLevel.Info);
            return;
        }

        Game1.mailbox.Remove(RobinRepairLetterId);
        Game1.player.mailReceived.Remove(RobinRepairLetterId);
        Game1.MasterPlayer.mailReceived.Remove(RobinRepairLetterId);
        this.RemoveQuest(RobinRepairQuestId);

        this.saveData.RobinRepairFollowUpPending = true;
        this.saveData.RobinRepairLetterSent = false;
        this.saveData.RobinRepairQuestAdded = false;
        this.saveData.RobinRepairConversationCompleted = false;
        this.TryAddRobinRepairLetterToMailbox("console command");
    }

    private void OnTourismBusStopCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("[StardewTourism] Load a save first.", LogLevel.Info);
            return;
        }

        this.OpenBusStopDonationMenu();
    }

    private void OnTourismResetCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("[StardewTourism] Load a save first.", LogLevel.Info);
            return;
        }

        this.saveData.IntroLetterSent = false;
        this.saveData.RobinRepairFollowUpPending = false;
        this.saveData.RobinRepairLetterSent = false;
        this.saveData.RobinRepairQuestAdded = false;
        this.saveData.RobinRepairConversationCompleted = false;
        this.saveData.TalkToLewisQuestAdded = false;
        this.saveData.LewisPermitConversationStarted = false;
        this.saveData.PersuasionQuestAdded = false;
        this.saveData.TourismUnlocked = false;
        this.saveData.TourismReputation = 0;
        this.saveData.RouteType = "None";
        this.saveData.BusStopRepairCompleted = false;
        this.saveData.BusStopRepairQuestAdded = false;
        this.saveData.DockRepairCompleted = false;
        this.saveData.DockRepairQuestAdded = false;
        this.saveData.RailroadRepairCompleted = false;
        this.saveData.RailroadRepairQuestAdded = false;
        this.saveData.BusStopBundleWoodDelivered = 0;
        this.saveData.BusStopBundleStoneDelivered = 0;
        this.saveData.BusStopBundleIronDelivered = 0;
        this.saveData.BusStopBundleHardwoodDelivered = 0;
        this.saveData.BusStopBundleCoffeeDelivered = 0;
        this.saveData.BusStopBundleBreadDelivered = 0;

        Game1.mailbox.Remove(IntroLetterId);
        Game1.mailbox.Remove(RobinRepairLetterId);
        Game1.player.mailReceived.Remove(IntroLetterId);
        Game1.player.mailReceived.Remove(RobinRepairLetterId);
        Game1.MasterPlayer.mailReceived.Remove(IntroLetterId);
        Game1.MasterPlayer.mailReceived.Remove(RobinRepairLetterId);
        this.RemoveQuest(TalkToLewisQuestId);
        this.RemoveQuest(PersuadeLewisQuestId);
        this.RemoveQuest(RobinRepairQuestId);
        this.RemoveQuest(BusStopRepairQuestId);
        this.RemoveQuest(DockRepairQuestId);
        this.RemoveQuest(RailroadRepairQuestId);

        this.TryAddIntroLetterToMailbox("reset command");
        this.Monitor.Log("[StardewTourism] Tourism intro state reset.", LogLevel.Info);
        this.ShowHudDebug("관광모드 상태 초기화. 편지함을 확인하세요.");
    }

    private void ShowHudDebug(string message)
    {
        Game1.addHUDMessage(new HUDMessage("[관광모드] " + message, HUDMessage.newQuest_type));
    }
}
