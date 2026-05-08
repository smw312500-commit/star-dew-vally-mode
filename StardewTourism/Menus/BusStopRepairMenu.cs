using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewTourism.Models;
using StardewValley;
using StardewValley.Menus;

namespace StardewTourism.Menus;

internal sealed class BusStopRepairMenu : IClickableMenu
{
    private enum MenuPage
    {
        Selection,
        BusStopBundle,
        LeftCollectionPlaceholder,
        RightCollectionPlaceholder
    }

    private const string BundleId = "bus_stop";
    private const int SourceWidth = 320;
    private const int SourceHeight = 180;
    private const int MenuScale = 4;
    private const int MenuWidth = SourceWidth * MenuScale;
    private const int MenuHeight = SourceHeight * MenuScale;

    private static readonly Rectangle SelectionBackgroundSource = new(0, 0, 320, 180);
    private static readonly Rectangle DetailBackgroundSource = new(320, 0, 320, 180);
    private static readonly Rectangle GiftIconSource = new(548, 262, 18, 18);
    private static readonly Rectangle JunimoTransportPreviewSource = new(545, 213, 32, 32);
    private static readonly Point SelectionGiftOffset = new(136, 28);
    private static readonly Point SelectionGiftLeftBranchOffset = new(66, 62);
    private static readonly Point SelectionGiftRightBranchOffset = new(218, 62);
    private static readonly Point InventoryOffset = new(32, 35);
    private static readonly Rectangle PreviewFrameBoundsSource = new(218, 22, 32, 33);
    private static readonly Point RequirementIconsStart = new(195, 67);
    private static readonly Point DonationSlotsStart = new(198, 118);
    private static readonly Rectangle DonationPanelBoundsSource = new(171, 102, 106, 47);
    private static readonly Rectangle DonationSlotBackgroundSource = new(512, 244, 18, 16);
    private const int RequirementColumns = 3;
    private const int DonationColumns = 3;
    private const int InventorySlotGapSource = 2;
    private const int RequirementIconSizeSource = 16;
    private const int RequirementIconStepXSource = 28;
    private const int RequirementIconStepYSource = 18;
    private const int DonationSlotStepXSource = 24;
    private const int DonationSlotStepYSource = 18;
    private const float SelectionGiftScale = 4f;
    private const float RequirementIconScale = 1f;
    private const float DonationItemScale = 0.78f;

    private readonly TourismSaveData saveData;
    private readonly Action saveNow;
    private readonly Action onCompleted;
    private readonly IReadOnlyList<Requirement> requirements;
    private readonly Texture2D junimoNoteTexture;
    private readonly Texture2D giftIconTexture;
    private InventoryMenu inventory;
    private Item? heldItem;
    private Item? hoveredItem;
    private string hoverText = "";
    private string hoverTitle = "";
    private MenuPage currentPage = MenuPage.Selection;

    public BusStopRepairMenu(IModHelper helper, TourismSaveData saveData, Action saveNow, Action onCompleted)
        : base(GetCenteredX(), GetCenteredY(), MenuWidth, MenuHeight, showUpperRightCloseButton: true)
    {
        this.saveData = saveData;
        this.saveNow = saveNow;
        this.onCompleted = onCompleted;

        BundleDefinitionData bundleDefinition = LoadBundleDefinition(helper);
        this.requirements = bundleDefinition.Requirements.Select(this.CreateRequirement).ToArray();
        this.junimoNoteTexture = helper.ModContent.Load<Texture2D>("assets/JunimoNote.png");
        this.giftIconTexture = helper.ModContent.Load<Texture2D>("assets/JunimoNote.ko-KR.png");
        this.inventory = this.CreateInventoryMenu();

        this.MarkCompleteIfReady(showMessage: false);
    }

    public override bool readyToClose()
    {
        return this.heldItem is null;
    }

    public override void receiveKeyPress(Keys key)
    {
        if (this.heldItem is not null)
            return;

        base.receiveKeyPress(key);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.upperRightCloseButton is not null && this.upperRightCloseButton.containsPoint(x, y) && this.readyToClose())
        {
            this.exitThisMenu();
            return;
        }

        if (this.currentPage == MenuPage.Selection)
        {
            if (this.GetSelectionGiftBounds(SelectionGiftOffset).Contains(x, y))
            {
                this.OpenPage(MenuPage.BusStopBundle);
            }
            else if (this.GetSelectionGiftBounds(SelectionGiftLeftBranchOffset).Contains(x, y))
            {
                this.OpenPage(MenuPage.LeftCollectionPlaceholder);
            }
            else if (this.GetSelectionGiftBounds(SelectionGiftRightBranchOffset).Contains(x, y))
            {
                this.OpenPage(MenuPage.RightCollectionPlaceholder);
            }

            return;
        }

        if (this.currentPage == MenuPage.BusStopBundle && this.TryDonateHeldItemToSlot(x, y))
            return;

        this.heldItem = this.inventory.leftClick(x, y, this.heldItem, playSound);
    }

    public override void receiveRightClick(int x, int y, bool playSound = true)
    {
        if (this.currentPage == MenuPage.Selection)
            return;

        if (this.currentPage == MenuPage.BusStopBundle && this.TryDonateHeldItemToSlot(x, y))
            return;

        this.heldItem = this.inventory.rightClick(x, y, this.heldItem, playSound);
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        this.upperRightCloseButton?.tryHover(x, y, 0.5f);

        this.hoveredItem = null;
        this.hoverText = "";
        this.hoverTitle = "";

        if (this.currentPage == MenuPage.Selection)
        {
            if (this.GetSelectionGiftBounds(SelectionGiftOffset).Contains(x, y))
            {
                this.hoverTitle = "버스정류장 보수";
                this.hoverText = "꾸러미를 열어 필요한 재료를 확인하세요.";
            }

            return;
        }

        this.hoveredItem = this.inventory.hover(x, y, this.heldItem);
        this.hoverText = this.inventory.hoverText;
        this.hoverTitle = this.inventory.hoverTitle;

        if (this.currentPage != MenuPage.BusStopBundle)
            return;

        if (this.TrySetRequirementHover(x, y, this.GetRequirementDisplayBounds()))
            return;

        this.TrySetRequirementHover(x, y, this.GetDonationSlotBounds());
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.xPositionOnScreen = GetCenteredX();
        this.yPositionOnScreen = GetCenteredY();
        this.initializeUpperRightCloseButton();
        this.inventory = this.CreateInventoryMenu();
    }

    public override void draw(SpriteBatch b)
    {
        Rectangle backgroundSource = this.currentPage == MenuPage.Selection ? SelectionBackgroundSource : DetailBackgroundSource;
        b.Draw(this.junimoNoteTexture, new Vector2(this.xPositionOnScreen, this.yPositionOnScreen), backgroundSource, Color.White, 0f, Vector2.Zero, MenuScale, SpriteEffects.None, 0.1f);

        if (this.currentPage == MenuPage.Selection)
        {
            this.DrawSelectionGift(b);
        }
        else
        {
            this.DrawBundlePreview(b);
            this.inventory.draw(b);

            if (this.currentPage == MenuPage.BusStopBundle)
            {
                this.DrawRequirementIcons(b);
                this.DrawDonationSlots(b);
            }
        }

        base.draw(b);

        this.heldItem?.drawInMenu(b, new Vector2(Game1.getOldMouseX() + 16, Game1.getOldMouseY() + 16), 1f);

        if (this.hoveredItem is not null)
            IClickableMenu.drawToolTip(b, this.hoverText, this.hoverTitle, this.hoveredItem);
        else if (!string.IsNullOrWhiteSpace(this.hoverText))
            IClickableMenu.drawHoverText(b, this.hoverText, Game1.smallFont, boldTitleText: this.hoverTitle);

        this.drawMouse(b);
    }

    protected override void cleanupBeforeExit()
    {
        if (this.heldItem is not null)
        {
            Utility.CollectOrDrop(this.heldItem);
            this.heldItem = null;
        }

        base.cleanupBeforeExit();
    }

    private static BundleDefinitionData LoadBundleDefinition(IModHelper helper)
    {
        BundleConfigData? config = helper.Data.ReadJsonFile<BundleConfigData>("assets/bundles.json");
        if (config?.Bundles is null || !config.Bundles.TryGetValue(BundleId, out BundleDefinitionData? bundleDefinition))
            throw new InvalidOperationException($"Bundle definition '{BundleId}' is missing from assets/bundles.json.");

        if (bundleDefinition.Requirements.Count == 0)
            throw new InvalidOperationException($"Bundle definition '{BundleId}' has no requirements.");

        return bundleDefinition;
    }

    private Requirement CreateRequirement(BundleRequirementData requirementData)
    {
        if (string.IsNullOrWhiteSpace(requirementData.ItemId))
            throw new InvalidOperationException($"Bundle '{BundleId}' has a requirement with no ItemId.");

        if (string.IsNullOrWhiteSpace(requirementData.ProgressKey))
            throw new InvalidOperationException($"Bundle '{BundleId}' requirement '{requirementData.ItemId}' has no ProgressKey.");

        if (requirementData.Target <= 0)
            throw new InvalidOperationException($"Bundle '{BundleId}' requirement '{requirementData.ItemId}' must have a Target above 0.");

        string progressKey = requirementData.ProgressKey;
        return new Requirement(
            progressKey,
            requirementData.ItemId,
            requirementData.Target,
            () => this.GetDeliveredAmount(progressKey),
            value => this.SetDeliveredAmount(progressKey, value)
        );
    }

    private InventoryMenu CreateInventoryMenu()
    {
        return new InventoryMenu(
            this.GetSourceX(InventoryOffset.X),
            this.GetSourceY(InventoryOffset.Y),
            playerInventory: true,
            actualInventory: null,
            highlightMethod: this.HighlightDonationItem,
            capacity: 36,
            rows: 6,
            horizontalGap: InventorySlotGapSource * MenuScale,
            verticalGap: InventorySlotGapSource * MenuScale,
            drawSlots: false
        );
    }

    private bool HighlightDonationItem(Item item)
    {
        if (this.currentPage != MenuPage.BusStopBundle)
            return false;

        return this.requirements.Any(requirement =>
            requirement.GetRemaining() > 0
            && item.QualifiedItemId == requirement.ItemId
        );
    }

    private bool TryDonateHeldItemToSlot(int x, int y)
    {
        if (this.currentPage != MenuPage.BusStopBundle || this.heldItem is null || this.saveData.BusStopRepairCompleted)
            return false;

        foreach ((Requirement requirement, Rectangle bounds) in this.GetDonationSlotBounds())
        {
            if (!bounds.Contains(x, y))
                continue;

            if (this.heldItem.QualifiedItemId != requirement.ItemId || requirement.GetRemaining() <= 0)
            {
                Game1.playSound("cancel");
                return true;
            }

            this.DonateToRequirement(requirement);
            return true;
        }

        return false;
    }

    private void DonateToRequirement(Requirement requirement)
    {
        int amount = Math.Min(this.heldItem!.Stack, requirement.GetRemaining());
        requirement.SetDelivered(requirement.GetDelivered() + amount);
        this.heldItem = this.heldItem.ConsumeStack(amount);
        Game1.playSound("newArtifact");
        this.saveNow();
        this.MarkCompleteIfReady(showMessage: true);
    }

    private void MarkCompleteIfReady(bool showMessage)
    {
        if (this.saveData.BusStopRepairCompleted || this.requirements.Any(requirement => requirement.GetRemaining() > 0))
            return;

        this.saveData.BusStopRepairCompleted = true;
        this.saveNow();
        this.onCompleted();

        if (showMessage)
        {
            Game1.playSound("reward");
            Game1.addHUDMessage(new HUDMessage("[관광모드] 버스정류장 보수 작업이 완료되었습니다.", HUDMessage.newQuest_type));
        }
    }

    private void OpenPage(MenuPage page)
    {
        this.currentPage = page;
        Game1.playSound("bigSelect");
    }

    private void DrawSelectionGift(SpriteBatch b)
    {
        this.DrawGiftIcon(b, SelectionGiftLeftBranchOffset, 0.86f);
        this.DrawGiftIcon(b, SelectionGiftRightBranchOffset, 0.86f);

        Rectangle bounds = this.GetSelectionGiftBounds(SelectionGiftOffset);
        this.DrawGiftIcon(b, SelectionGiftOffset, 0.9f);

        if (bounds.Contains(Game1.getOldMouseX(), Game1.getOldMouseY()))
            b.Draw(Game1.staminaRect, bounds, Color.White * 0.12f);

        Rectangle leftBounds = this.GetSelectionGiftBounds(SelectionGiftLeftBranchOffset);
        if (leftBounds.Contains(Game1.getOldMouseX(), Game1.getOldMouseY()))
            b.Draw(Game1.staminaRect, leftBounds, Color.White * 0.12f);

        Rectangle rightBounds = this.GetSelectionGiftBounds(SelectionGiftRightBranchOffset);
        if (rightBounds.Contains(Game1.getOldMouseX(), Game1.getOldMouseY()))
            b.Draw(Game1.staminaRect, rightBounds, Color.White * 0.12f);
    }

/*

 ㄹ    private void DrawBundlePreview(SpriteBatch b)
*/
    private void DrawBundlePreview(SpriteBatch b)
    {
        Rectangle frameBounds = this.GetSourceRectangle(
            PreviewFrameBoundsSource.X,
            PreviewFrameBoundsSource.Y,
            PreviewFrameBoundsSource.Width,
            PreviewFrameBoundsSource.Height
        );

        this.DrawTextureFit(b, this.junimoNoteTexture, JunimoTransportPreviewSource, frameBounds, 0.9f);
    }

    private void DrawRequirementIcons(SpriteBatch b)
    {
        foreach ((Requirement requirement, Rectangle bounds) in this.GetRequirementDisplayBounds())
        {
            bool complete = requirement.GetDelivered() >= requirement.Target;
            Item item = ItemRegistry.Create(requirement.ItemId, requirement.Target);

            item.drawInMenu(
                b,
                this.GetCenteredItemPosition(bounds, RequirementIconScale),
                RequirementIconScale,
                complete ? 0.55f : 1f,
                0.9f,
                StackDrawType.Draw,
                Color.White,
                drawShadow: true
            );

            if (complete)
                b.Draw(Game1.staminaRect, bounds, Color.LightGreen * 0.2f);
        }
    }

    private void DrawDonationSlots(SpriteBatch b)
    {
        foreach ((Requirement requirement, Rectangle bounds) in this.GetDonationSlotBounds())
        {
            int delivered = Math.Min(requirement.GetDelivered(), requirement.Target);
            bool complete = delivered >= requirement.Target;

            b.Draw(this.giftIconTexture, bounds, DonationSlotBackgroundSource, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.85f);

            if (delivered > 0)
            {
                Item item = ItemRegistry.Create(requirement.ItemId);
                item.drawInMenu(
                    b,
                    this.GetCenteredItemPosition(bounds, DonationItemScale),
                    DonationItemScale,
                    complete ? 1f : 0.8f,
                    0.9f,
                    StackDrawType.Hide,
                    Color.White,
                    drawShadow: true
                );
            }

            if (complete)
                b.Draw(Game1.staminaRect, bounds, Color.LightGreen * 0.2f);
        }
    }

    private Rectangle GetSelectionGiftBounds(Point offset)
    {
        int size = (int)(GiftIconSource.Width * SelectionGiftScale);
        return new Rectangle(
            this.GetSourceX(offset.X),
            this.GetSourceY(offset.Y),
            size,
            size
        );
    }

    private void DrawGiftIcon(SpriteBatch b, Point offset, float layerDepth)
    {
        Vector2 position = new(this.GetSourceX(offset.X), this.GetSourceY(offset.Y));
        b.Draw(this.giftIconTexture, position, GiftIconSource, Color.White, 0f, Vector2.Zero, SelectionGiftScale, SpriteEffects.None, layerDepth);
    }

    private IEnumerable<(Requirement Requirement, Rectangle Bounds)> GetRequirementDisplayBounds()
    {
        for (int i = 0; i < this.requirements.Count; i++)
        {
            int col = i % RequirementColumns;
            int row = i / RequirementColumns;

            yield return (
                this.requirements[i],
                this.GetSourceRectangle(
                    RequirementIconsStart.X + col * RequirementIconStepXSource,
                    RequirementIconsStart.Y + row * RequirementIconStepYSource,
                    RequirementIconSizeSource,
                    RequirementIconSizeSource
                )
            );
        }
    }

    private IEnumerable<(Requirement Requirement, Rectangle Bounds)> GetDonationSlotBounds()
    {
        for (int i = 0; i < this.requirements.Count; i++)
        {
            int col = i % DonationColumns;
            int row = i / DonationColumns;

            yield return (
                this.requirements[i],
                this.GetSourceRectangle(
                    DonationSlotsStart.X + col * DonationSlotStepXSource,
                    DonationSlotsStart.Y + row * DonationSlotStepYSource,
                    DonationSlotBackgroundSource.Width,
                    DonationSlotBackgroundSource.Height
                )
            );
        }
    }

    private bool TrySetRequirementHover(int x, int y, IEnumerable<(Requirement Requirement, Rectangle Bounds)> boundsList)
    {
        foreach ((Requirement requirement, Rectangle bounds) in boundsList)
        {
            if (!bounds.Contains(x, y))
                continue;

            Item item = ItemRegistry.Create(requirement.ItemId);
            int delivered = requirement.GetDelivered();
            this.hoveredItem = item;
            this.hoverTitle = item.DisplayName;
            this.hoverText = $"{Math.Min(delivered, requirement.Target)} / {requirement.Target}";
            return true;
        }

        return false;
    }

    private int GetDeliveredAmount(string progressKey)
    {
        return progressKey switch
        {
            "bus_stop_wood" => this.saveData.BusStopBundleWoodDelivered,
            "bus_stop_stone" => this.saveData.BusStopBundleStoneDelivered,
            "bus_stop_iron" => this.saveData.BusStopBundleIronDelivered,
            "bus_stop_hardwood" => this.saveData.BusStopBundleHardwoodDelivered,
            "bus_stop_coffee" => this.saveData.BusStopBundleCoffeeDelivered,
            "bus_stop_bread" => this.saveData.BusStopBundleBreadDelivered,
            _ => throw new InvalidOperationException($"Unknown bundle progress key '{progressKey}'.")
        };
    }

    private void SetDeliveredAmount(string progressKey, int value)
    {
        switch (progressKey)
        {
            case "bus_stop_wood":
                this.saveData.BusStopBundleWoodDelivered = value;
                return;
            case "bus_stop_stone":
                this.saveData.BusStopBundleStoneDelivered = value;
                return;
            case "bus_stop_iron":
                this.saveData.BusStopBundleIronDelivered = value;
                return;
            case "bus_stop_hardwood":
                this.saveData.BusStopBundleHardwoodDelivered = value;
                return;
            case "bus_stop_coffee":
                this.saveData.BusStopBundleCoffeeDelivered = value;
                return;
            case "bus_stop_bread":
                this.saveData.BusStopBundleBreadDelivered = value;
                return;
            default:
                throw new InvalidOperationException($"Unknown bundle progress key '{progressKey}'.");
        }
    }

    private void DrawTextureFit(SpriteBatch b, Texture2D texture, Rectangle source, Rectangle destination, float layerDepth)
    {
        float scale = Math.Min(destination.Width / (float)source.Width, destination.Height / (float)source.Height);
        int drawWidth = (int)(source.Width * scale);
        int drawHeight = (int)(source.Height * scale);
        Rectangle drawBounds = new(
            destination.Center.X - drawWidth / 2,
            destination.Center.Y - drawHeight / 2,
            drawWidth,
            drawHeight
        );

        b.Draw(texture, drawBounds, source, Color.White, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
    }

    private Rectangle GetSourceRectangle(int x, int y, int width, int height)
    {
        return new Rectangle(
            this.GetSourceX(x),
            this.GetSourceY(y),
            width * MenuScale,
            height * MenuScale
        );
    }

    private int GetSourceX(int sourceX)
    {
        return this.xPositionOnScreen + sourceX * MenuScale;
    }

    private int GetSourceY(int sourceY)
    {
        return this.yPositionOnScreen + sourceY * MenuScale;
    }

    private Vector2 GetCenteredItemPosition(Rectangle bounds, float scale)
    {
        float iconSize = 64f * scale;
        return new Vector2(
            bounds.Center.X - iconSize / 2f,
            bounds.Center.Y - iconSize / 2f
        );
    }

    private static int GetCenteredX()
    {
        return Game1.uiViewport.Width / 2 - MenuWidth / 2;
    }

    private static int GetCenteredY()
    {
        return Game1.uiViewport.Height / 2 - MenuHeight / 2;
    }

    private sealed record Requirement(
        string ProgressKey,
        string ItemId,
        int Target,
        Func<int> GetDelivered,
        Action<int> SetDelivered
    )
    {
        public int GetRemaining()
        {
            return Math.Max(0, this.Target - this.GetDelivered());
        }
    }
}
