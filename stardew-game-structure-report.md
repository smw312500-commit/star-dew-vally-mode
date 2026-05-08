# Stardew Valley Game Structure Report for StardewTourism

## 1. 조사 목적

- 이 보고서는 StardewTourism 대형 모드를 구현하기 전에 Stardew Valley 1.6 설치 폴더의 모딩 관련 구조를 읽기 전용으로 정리하기 위해 작성했다.
- 목표는 다음 CLI, AI, 또는 개발자가 "어떤 원본 데이터가 어디에 있고, StardewTourism에서는 어떤 방식으로 패치해야 하는지"를 빠르게 이해하는 것이다.
- StardewTourism은 3년차 이후, 마을회관 완료 또는 조자 루트 완료 뒤 관광/정치경제 콘텐츠를 여는 모드다. 따라서 NPC, 이벤트, 퀘스트, 아이템, 기계, 숙성, 상점, 맵, 메일, 저장 데이터 구조가 모두 중요하다.
- 원본 파일은 직접 수정하지 않는다. 필요한 변경은 SMAPI C# 모드, Content Patcher, 또는 둘의 조합으로 적용해야 한다.

## 2. 조사 환경

- OS: Windows, PowerShell 환경
- Stardew Valley 설치 경로: `E:\SteamLibrary\steamapps\common\Stardew Valley`
- 상대 기준 경로: `.`
- Stardew Valley 버전: `1.6.15.24356`
- SMAPI 설치 여부: 설치됨
- SMAPI 버전: `4.2.1`
- SMAPI 실행 파일: `E:\SteamLibrary\steamapps\common\Stardew Valley\StardewModdingAPI.exe` / `.\StardewModdingAPI.exe`
- Mods 폴더 경로: `E:\SteamLibrary\steamapps\common\Stardew Valley\Mods` / `.\Mods`
- 조사 시점: `2026-04-25 23:43:34 +09:00`
- 현재 설치된 모드:
  - `SMAPI.ConsoleCommands` version `4.2.1`
  - `SMAPI.SaveBackup` version `4.2.1`
- Content Patcher 설치 여부: 확인 결과 `.\Mods\ContentPatcher` 없음
- Generic Mod Config Menu 설치 여부: 확인 결과 `.\Mods\GenericModConfigMenu` 없음
- 확인하지 못한 항목:
  - 대부분의 원본 데이터가 `.xnb` 바이너리 형태라 파일 내부 값을 직접 확정하지 않았다.
  - 맥주, 와인, 밀, 오크통, 케그의 정확한 내부 ID와 모든 이벤트 조건 문자열은 XNB를 언팩하거나 SMAPI/Content Patcher 런타임 로그로 추가 확인이 필요하다.
  - Community Center 완료, Joja 완료, 버스 수리 완료의 정확한 Game State Query 표현은 실제 모드 개발 단계에서 공식 문서 또는 런타임 테스트로 검증해야 한다.

## 3. 전체 폴더 구조 요약

```text
E:\SteamLibrary\steamapps\common\Stardew Valley
├─ Content
│  ├─ Animals
│  ├─ Buildings
│  ├─ Characters
│  │  ├─ Dialogue
│  │  ├─ Farmer
│  │  ├─ Monsters
│  │  └─ schedules
│  ├─ Data
│  │  └─ Events
│  ├─ Effects
│  ├─ Fonts
│  ├─ LooseSprites
│  ├─ Maps
│  ├─ Minigames
│  ├─ Portraits
│  ├─ Strings
│  ├─ TerrainFeatures
│  ├─ TileSheets
│  ├─ VolcanoLayouts
│  └─ XACT
├─ Mods
│  ├─ ConsoleCommands
│  └─ SaveBackup
├─ smapi-internal
│  └─ i18n
├─ Stardew Valley.exe
├─ Stardew Valley.dll
├─ StardewModdingAPI.exe
├─ StardewModdingAPI.dll
├─ StardewValley.GameData.dll
├─ StardewValley.GameData.xml
└─ StardewModdingAPI.xml
```

- `Content`: 원본 게임 데이터와 리소스. 직접 수정 금지.
- `Content\Data`: 아이템, 캐릭터, 상점, 기계, 작물, 퀘스트, 메일 등 주요 데이터 XNB.
- `Content\Data\Events`: 장소별 이벤트 데이터 XNB.
- `Content\Characters`: NPC 스프라이트와 하위 대사/스케줄 데이터.
- `Content\Portraits`: NPC 초상화.
- `Content\Maps`: 장소 맵, 계절 타일시트, 실내/실외 맵 XNB.
- `Mods`: SMAPI가 로드하는 모드 위치. StardewTourism은 이 하위에 두는 것이 안전하다.
- `StardewModdingAPI.xml`: SMAPI API 문서. `AssetRequested`, `DayStarted`, 저장 이벤트 등을 확인할 수 있다.
- `StardewValley.GameData.xml`: Stardew Valley 1.6 GameData 타입 문서. `CharacterData`, `MachineData`, `ObjectData`, `ShopData`, `SpecialOrderData`, `LocationData`, `CropData` 등의 필드를 확인할 수 있다.

## 4. 모딩에 중요한 데이터 위치

| 분야 | 파일/폴더 경로 | 역할 | StardewTourism에서의 용도 | 원본 수정 여부 |
|---|---|---|---|---|
| NPC | `E:\...\Content\Data\Characters.xnb` / `.\Content\Data\Characters.xnb` | 1.6 NPC 기본 데이터 | 관광 코디네이터/관광객 NPC의 기본 데이터 참고 및 패치 대상 | 수정 금지 |
| NPC Sprites | `E:\...\Content\Characters\*.xnb` / `.\Content\Characters\*.xnb` | NPC 스프라이트 | Lewis, Pierre, Gus 등 기존 NPC 참고. 신규 NPC는 모드 자체 asset으로 제공 | 수정 금지 |
| Portraits | `E:\...\Content\Portraits\*.xnb` / `.\Content\Portraits\*.xnb` | NPC 초상화 | 신규 NPC 초상화 규격 참고. 원본 복사 금지 | 수정 금지 |
| Dialogue | `E:\...\Content\Characters\Dialogue\*.xnb` / `.\Content\Characters\Dialogue\*.xnb` | NPC별 대사 | 루이스 협박성 관광 허가 대사, 거스 납품 대사, 피에르 몰락 대사 참고 | 수정 금지 |
| Schedules | `E:\...\Content\Characters\schedules\*.xnb` / `.\Content\Characters\schedules\*.xnb` | NPC별 스케줄 | Pierre 재배치, 관광객 방문, 코디네이터 근무 스케줄 참고 | 수정 금지 |
| Events | `E:\...\Content\Data\Events\*.xnb` / `.\Content\Data\Events\*.xnb` | 장소별 이벤트 | 루이스 관광 허가, 선거, 조자/마을회관 분기 이벤트 참고 | 수정 금지 |
| Quests | `E:\...\Content\Data\Quests.xnb` / `.\Content\Data\Quests.xnb` | 일반 퀘스트 | 관광객 방문 퀘스트, 위스키 납품 퀘스트 참고 | 수정 금지 |
| Special Orders | `E:\...\Content\Data\SpecialOrders.xnb` / `.\Content\Data\SpecialOrders.xnb` | 특별 주문 | 거스 납품, 관광객 의뢰를 Special Order로 구현할 때 참고 | 수정 금지 |
| Objects | `E:\...\Content\Data\Objects.xnb` / `.\Content\Data\Objects.xnb` | 일반 아이템 데이터 | 미숙성 위스키, 위스키, 증류기 아이템 데이터 참고 | 수정 금지 |
| Big Craftables | `E:\...\Content\Data\BigCraftables.xnb` / `.\Content\Data\BigCraftables.xnb` | 큰 제작물/기계 데이터 | 증류기가 큰 제작물로 필요한 경우 참고 | 수정 금지 |
| Machines | `E:\...\Content\Data\Machines.xnb` / `.\Content\Data\Machines.xnb` | 1.6 기계 입출력 규칙 | 맥주 -> 미숙성 위스키 처리 가능성 검토 핵심 | 수정 금지 |
| Crafting | `E:\...\Content\Data\CraftingRecipes.xnb` / `.\Content\Data\CraftingRecipes.xnb` | 제작법 | 증류기 제작법 추가 | 수정 금지 |
| Crops | `E:\...\Content\Data\Crops.xnb` / `.\Content\Data\Crops.xnb` | 작물 데이터 | 밀 기반 루프 참고, 새 작물 추가 시 참고 | 수정 금지 |
| Shops | `E:\...\Content\Data\Shops.xnb` / `.\Content\Data\Shops.xnb` | 상점 재고/주인/조건 | Pierre, Joja, Gus, 관광 직판장, 프랜차이즈 상점 | 수정 금지 |
| Maps | `E:\...\Content\Maps\*.xnb` / `.\Content\Maps\*.xnb` | 맵과 타일시트 | 관광객 등장지, 안내소, 증류소, 조자 호텔, 농장 2호점 참고 | 수정 금지 |
| Mail | `E:\...\Content\Data\mail.xnb` / `.\Content\Data\mail.xnb` | 게임 내 편지 | 루이스 관광 허가 편지, 거스 납품 요청 편지 | 수정 금지 |
| Locations | `E:\...\Content\Data\Locations.xnb` / `.\Content\Data\Locations.xnb` | 1.6 위치 메타데이터 | 신규 장소, 위치별 데이터, 생성 조건 참고 | 수정 금지 |
| API Docs | `E:\...\StardewModdingAPI.xml` / `.\StardewModdingAPI.xml` | SMAPI API 문서 | SaveData, 이벤트 훅, AssetRequested 확인 | 읽기 전용 |
| GameData Docs | `E:\...\StardewValley.GameData.xml` / `.\StardewValley.GameData.xml` | 1.6 GameData 타입 문서 | MachineData, ShopData, CharacterData 구조 참고 | 읽기 전용 |

## 5. NPC 관련 조사

### Lewis

- 스프라이트: `.\Content\Characters\Lewis.xnb`, `Lewis_Beach.xnb`, `Lewis_Winter.xnb`
- 초상화: `.\Content\Portraits\Lewis.xnb`, `Lewis_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Lewis.xnb` 및 지역화 파일
- 스케줄: `.\Content\Characters\schedules\Lewis.xnb`
- 이벤트 관련 후보: `.\Content\Data\Events\ManorHouse.xnb`, `Town.xnb`, `Farm.xnb`, `CommunityCenter.xnb`
- StardewTourism 활용:
  - 3년차 이후 편지 또는 이벤트로 관광 개발 허가 트리거.
  - 루이스의 약점/팬티 관련 블랙코미디 이벤트는 기존 이벤트 구조를 참고하되 원본 이벤트는 수정하지 않고 새 이벤트를 추가해야 한다.
  - 선거 이벤트에서는 Lewis와 플레이어의 정치적 대립 축으로 사용.

### Pierre

- 스프라이트: `.\Content\Characters\Pierre.xnb`, `Pierre_Beach.xnb`, `Pierre_Winter.xnb`
- 초상화: `.\Content\Portraits\Pierre.xnb`, `Pierre_Beach.xnb`, `Pierre_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Pierre.xnb`
- 스케줄: `.\Content\Characters\schedules\Pierre.xnb`
- 상점/맵: `.\Content\Data\Shops.xnb`, `.\Content\Maps\SeedShop.xnb`
- 이벤트 관련 후보: `.\Content\Data\Events\SeedShop.xnb`, `Town.xnb`
- StardewTourism 활용:
  - 조자 루트에서 상점 인수, 피에르 몰락, 농장 2호점 관리인 재배치.
  - 스케줄 변경은 Content Patcher로 가능해 보이나, 조건부 장기 상태와 농장 위치 배치까지 포함하면 SMAPI 보조가 필요할 수 있다.

### Gus

- 스프라이트: `.\Content\Characters\Gus.xnb`, `Gus_Winter.xnb`
- 초상화: `.\Content\Portraits\Gus.xnb`, `Gus_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Gus.xnb`
- 스케줄: `.\Content\Characters\schedules\Gus.xnb`
- 상점/맵: `.\Content\Data\Shops.xnb`, `.\Content\Maps\Saloon.xnb`
- 이벤트 관련 후보: `.\Content\Data\Events\Saloon.xnb`
- StardewTourism 활용:
  - 위스키 납품 루트, 살롱 관광 메뉴, 로컬 위스키 홍보.
  - 납품 의뢰는 일반 퀘스트, Special Order, 또는 SMAPI 커스텀 추적 방식 중 선택 가능.

### Morris/Joja

- 스프라이트: `.\Content\Characters\Morris.xnb`
- 초상화: `.\Content\Portraits\Morris.xnb`
- 대사 위치: Morris 전용 `Dialogue\Morris.xnb`는 확인되지 않았다. Joja 관련 대사는 이벤트/문자열/상점 데이터에 분산되어 있을 가능성이 있어 불확실.
- 맵: `.\Content\Maps\JojaMart.xnb`, `AbandonedJojaMart.xnb`, `CommunityCenter_Joja.xnb`, `MovieTheater*.xnb`
- 이벤트 관련 후보: `.\Content\Data\Events\JojaMart.xnb`, `CommunityCenter.xnb`, `Town.xnb`, `AbandonedJojaMart.xnb`
- StardewTourism 활용:
  - 조자 완료 후 관광 수익 기반 프랜차이즈 확장.
  - 조자 루트 완료 플래그는 저장 데이터 또는 Game State Query로 확인해야 하며 정확한 조건은 추가 검증 필요.

### Pam

- 스프라이트: `.\Content\Characters\Pam.xnb`, `Pam_Beach.xnb`, `Pam_Winter.xnb`
- 초상화: `.\Content\Portraits\Pam.xnb`, `Pam_Beach.xnb`, `Pam_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Pam.xnb`
- 스케줄: `.\Content\Characters\schedules\Pam.xnb`
- 관련 맵: `.\Content\Maps\BusStop.xnb`, `Trailer.xnb`, `Trailer_big.xnb`
- StardewTourism 활용:
  - 버스 수리 후 관광객 유입의 운송 담당자로 자연스럽다.
  - 관광객 주말 방문을 버스 정류장 이벤트나 SMAPI 일일 스폰 로직으로 연결 가능.

### Robin

- 스프라이트: `.\Content\Characters\Robin.xnb`, `Robin_Beach.xnb`, `Robin_Winter.xnb`
- 초상화: `.\Content\Portraits\Robin.xnb`, `Robin_Beach.xnb`, `Robin_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Robin.xnb`
- 스케줄: `.\Content\Characters\schedules\Robin.xnb`
- 관련 맵: `.\Content\Maps\ScienceHouse.xnb`, `Mountain.xnb`
- StardewTourism 활용:
  - 관광 안내소, 증류소, 조자 호텔, 농장 2호점 같은 건축/리모델링 의뢰의 담당자로 적합.
  - 실제 건물 시스템은 SMAPI C#이 필요할 가능성이 높다.

### Willy

- 스프라이트: `.\Content\Characters\Willy.xnb`, `Willy_Winter.xnb`
- 초상화: `.\Content\Portraits\Willy.xnb`, `Willy_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Willy.xnb`
- 스케줄: `.\Content\Characters\schedules\Willy.xnb`
- 관련 맵: `.\Content\Maps\FishShop.xnb`, `Beach.xnb`, `BoatTunnel.xnb`
- StardewTourism 활용:
  - 해변 관광, 낚시 투어, 섬 관광 확장선 후보.

### Marnie

- 스프라이트: `.\Content\Characters\Marnie.xnb`, `Marnie_Beach.xnb`, `Marnie_Winter.xnb`
- 초상화: `.\Content\Portraits\Marnie.xnb`, `Marnie_Beach.xnb`, `Marnie_Winter.xnb`
- 대사: `.\Content\Characters\Dialogue\Marnie.xnb`
- 스케줄: `.\Content\Characters\schedules\Marnie.xnb`
- 관련 맵: `.\Content\Maps\AnimalShop.xnb`, `MarnieBarn.xnb`
- StardewTourism 활용:
  - 루이스 약점 이벤트와 연결될 가능성.
  - 관광 체험 농장, 목장 투어 같은 선택 콘텐츠에 활용 가능.

## 6. 이벤트/퀘스트 구조

- 이벤트 데이터 위치: `.\Content\Data\Events\*.xnb`
- 이벤트는 장소별로 나뉘며 예시는 다음과 같다.
  - `Town.xnb`: 마을 광장, 축제/회의/공개 장면 후보.
  - `ManorHouse.xnb`: 루이스 집 관련 이벤트 후보.
  - `SeedShop.xnb`: 피에르 상점 관련 이벤트 후보.
  - `Saloon.xnb`: 거스 술집 이벤트 후보.
  - `CommunityCenter.xnb`: 마을회관 완료 이후 분기 후보.
  - `JojaMart.xnb`: 조자 루트 관련 이벤트 후보.
  - `Farm.xnb`: 농장 2호점, 관광객 농장 방문 후보.
  - `BusStop.xnb`: 관광객 유입/도착 이벤트 후보.
- 이벤트 조건 구조는 XNB 내부라 직접 확인하지 않았다. Stardew Valley 이벤트는 일반적으로 이벤트 ID와 조건 문자열, 대사/행동 스크립트로 구성된다. 정확한 조건 문법은 Content Patcher 문서 또는 XNB 언팩으로 확인 필요.
- 루이스 관광 허가 이벤트:
  - 후보 장소: `ManorHouse`, `Town`, `Farm`.
  - 조건: 3년차 이후, 마을회관 또는 조자 완료, 루이스 약점 관련 선행 조건.
  - 구현은 Content Patcher 이벤트 추가로 가능해 보이나, 관광 시스템 해금 SaveData 기록은 SMAPI C#이 필요하다.
- 마을회관/조자 분기 이벤트:
  - 후보 장소: `CommunityCenter`, `JojaMart`, `Town`.
  - 분기 조건은 Game State Query 또는 SMAPI에서 저장/월드 상태 확인으로 처리.
- 선거/마을 회의 이벤트:
  - 후보 장소: `Town`, `ManorHouse`, `CommunityCenter`.
  - 큰 컷신과 분기 결과 저장이 필요하므로 Content Patcher 이벤트 + SMAPI SaveData 조합 권장.
- 퀘스트 데이터:
  - 일반 퀘스트: `.\Content\Data\Quests.xnb`
  - Special Order: `.\Content\Data\SpecialOrders.xnb`
  - 게시판/일반 납품/특별 주문의 내부 차이는 XNB를 직접 열람하지 않아 불확실하다.
- 관광객 방문 퀘스트:
  - 간단한 요청/납품이면 Quests 또는 Special Orders.
  - 방문객 스폰, 평판 보상, 주말 주기 제어는 SMAPI C# 필요.
- 거스 위스키 납품 퀘스트:
  - Special Order 형식이 잘 맞아 보인다.
  - 반복 납품, 관광 평판, 살롱 매출 반영은 SMAPI SaveData와 연동 권장.

## 7. 아이템/제작/가공 구조

- Object 데이터 위치: `.\Content\Data\Objects.xnb`
  - 일반 아이템, 작물 수확물, 음료, 가공품의 기본 데이터 후보.
  - 미숙성 위스키와 위스키는 원본을 수정하지 않고 새 object data로 추가해야 한다.
- BigCraftables 데이터 위치: `.\Content\Data\BigCraftables.xnb`
  - 기계가 큰 제작물 방식일 경우 참고.
- CraftingRecipe 데이터 위치: `.\Content\Data\CraftingRecipes.xnb`
  - 증류기 제작법 추가 대상.
- Machine 데이터 위치: `.\Content\Data\Machines.xnb`
  - Stardew Valley 1.6에는 `StardewValley.GameData.Machines.MachineData` 타입 문서가 있다.
  - 문서에서 확인한 핵심 구조:
    - `MachineData.HasInput`
    - `MachineData.HasOutput`
    - `MachineData.OutputRules`
    - `MachineData.AdditionalConsumedItems`
    - `MachineItemOutput`
    - `MachineOutputRule`
    - `MachineOutputTrigger`
    - `MachineOutputTriggerRule`
    - `MachineItemOutput.OutputMethod`는 C# static method를 호출할 수 있는 고급 필드
- Keg/Cask 등 참고 가능한 기계:
  - 데이터 위치상 `Machines.xnb`에 케그/기계 입출력 규칙이 있을 가능성이 높다.
  - `CraftingRecipes.xnb`와 `Objects.xnb`/`BigCraftables.xnb`도 함께 참고해야 한다.
  - 원본 내부 값은 XNB라 직접 확인하지 않았다.
- 맥주, 와인, 숙성품 관련 참고사항:
  - 맥주/와인/페일에일 등은 `Objects.xnb`와 `Machines.xnb`의 기존 output rule을 확인해야 한다.
  - 오크통 숙성은 Cask 관련 기계 데이터 또는 게임 코드 로직이 섞여 있을 수 있어 추가 확인 필요.
- 증류기 구현:
  - 증류기 아이템/기계 자체: Content Patcher 또는 SMAPI asset edit로 `Objects`, `BigCraftables`, `CraftingRecipes`, `Machines`에 추가 가능해 보임.
  - "맥주 1개 -> 미숙성 위스키 1개"는 1.6 `MachineData.OutputRules`만으로 가능할 가능성이 있다.
  - "맥주 3개 -> 미숙성 위스키 1개"는 `MachineData.AdditionalConsumedItems` 또는 output rule의 count 관련 필드로 가능할 수도 있으나, 현재 XNB 내부와 전체 필드를 완전 검증하지 않았으므로 불확실. 데이터로 안 되면 SMAPI C#에서 입력 수량을 검사/소모해야 한다.
- 오크통 숙성 구현:
  - 기존 Cask 규칙에 새 미숙성 위스키를 추가할 수 있다면 Content Patcher로 가능해 보인다.
  - 품질 상승, 숙성 시간, 지하실 제한 같은 동작이 하드코딩되어 있으면 SMAPI C# 보조가 필요할 수 있다.

## 8. 상점/경제 구조

- 상점 데이터 위치: `.\Content\Data\Shops.xnb`
- Pierre 상점:
  - 맵: `.\Content\Maps\SeedShop.xnb`
  - NPC: Pierre
  - 관광/조자 프랜차이즈 루트에서 재고 변경, 소유자 변경, 조건부 가격/품목 변경 후보.
- Joja 상점:
  - 맵: `.\Content\Maps\JojaMart.xnb`
  - NPC/인물: Morris
  - 조자 루트 완료 후 관광 수익 기반 확장, 프랜차이즈 상점 인수, 마을 상권 장악 이벤트 후보.
- Gus 술집:
  - 맵: `.\Content\Maps\Saloon.xnb`
  - NPC: Gus
  - 위스키 납품 후 판매 메뉴 추가, 관광객 매출 이벤트, 로컬 위스키 브랜딩 후보.
- Traveling Cart 등 기타 상점:
  - 데이터상 `Shops.xnb` 내에 여러 상점 데이터가 있을 가능성이 높다.
  - 이동/특수 상점 구조 참고 가능.
- 관광 수익/프랜차이즈/직판장 구현:
  - 상점 재고 조건부 변경은 Content Patcher로 가능해 보임.
  - 관광 수익, 평판, 세금/배당, 조자 인수 진행도 같은 커스텀 경제 상태는 SMAPI SaveData 필요.
  - 피에르를 농장 2호점 관리인으로 두려면 NPC 스케줄, 위치, 상호작용, 조건부 상점 열기 로직이 필요하며 SMAPI가 필요할 가능성이 높다.

## 9. 맵/위치 구조

- 주요 맵 위치:
  - Farm: `.\Content\Maps\Farm.xnb` 및 농장 변형 `Farm_*.xnb`
  - Town: `.\Content\Maps\Town.xnb`
  - BusStop: `.\Content\Maps\BusStop.xnb`
  - Community Center: `.\Content\Maps\CommunityCenter_Ruins.xnb`, `CommunityCenter_Refurbished.xnb`, `CommunityCenter_Joja.xnb`
  - JojaMart: `.\Content\Maps\JojaMart.xnb`
  - Saloon: `.\Content\Maps\Saloon.xnb`
  - PierreShop: `.\Content\Maps\SeedShop.xnb`
  - Lewis/Mayor house: `.\Content\Maps\ManorHouse.xnb`
  - Beach/FishShop: `.\Content\Maps\Beach.xnb`, `FishShop.xnb`
- 관광객 등장 후보 위치:
  - `BusStop`: 외부 관광객 도착 연출.
  - `Town`: 관광객 회유, 마을 회의, 선거 이벤트.
  - `Farm`: 농장 투어, 농장 2호점.
  - `Saloon`: 위스키 납품/시음 이벤트.
  - `CommunityCenter`: 마을회관 루트 관광조합/직판장.
  - `JojaMart`: 조자 루트 프랜차이즈 본부.
  - `Beach`, `Mountain`, `Forest`: 관광 코스 확장 후보.
- 새 장소 추가 시 주의점:
  - 맵은 XNB 원본을 직접 수정하지 않는다.
  - 신규 맵은 모드 asset으로 제공하고 SMAPI/Content Patcher로 위치 데이터와 워프를 추가한다.
  - Tiled로 다뤄야 할 가능성이 높은 파일: 신규 장소 맵, 안내소, 증류소, 호텔, 농장 2호점, 카지노.
  - Tiled 없이 데이터 패치 중심으로 가능한 것: 편지, 아이템, 제작법, 일부 상점 재고, 일부 이벤트 추가.
  - 기존 맵에 타일/워프/액션을 넣는 작업은 Content Patcher map patch로 가능하나 충돌 위험이 높다.

## 10. StardewTourism 기능별 구현 방식 판단

| 기능 | Content Patcher 가능성 | SMAPI 필요성 | 관련 원본 데이터 | 불확실한 점 |
|---|---|---|---|---|
| 루이스 편지 추가 | 가능해 보임 | 조건부 발송/중복 제어는 필요할 수 있음 | `Data/mail.xnb` | 3년차+루트완료 조건의 CP 표현 검증 필요 |
| 루이스 관광 허가 이벤트 | 가능해 보임 | 해금 플래그 저장은 필요 | `Data/Events/ManorHouse.xnb`, `Town.xnb` | 루이스 약점 선행 조건 확인 필요 |
| 3년차 이후 관광 시스템 해금 | 일부 가능 | 권장/필요 | 날짜, save state, SMAPI game loop | 멀티플레이어 호스트 기준 처리 필요 |
| 마을회관 완료/조자 완료 루트 분기 | 일부 가능 | 권장/필요 | `CommunityCenter*.xnb`, `JojaMart.xnb`, save flags | 정확한 완료 플래그/GSQ 추가 확인 필요 |
| 관광 평판 저장 | 어려움 | 필요 | 모드 전용 SaveData | 저장 키 설계 필요 |
| 관광객 NPC 추가 | 가능해 보임 | 주말 스폰/방문 제어는 필요 | `Data/Characters.xnb`, `Characters`, `Portraits`, schedules | 신규 NPC asset 규격 검증 필요 |
| 관광객 주말 방문 | 일부 가능 | 필요 | schedules, locations, SMAPI DayStarted | 방문 빈도/랜덤/충돌 처리 필요 |
| 관광객 퀘스트 | 가능해 보임 | 평판/반복/랜덤이면 필요 | `Data/Quests.xnb`, `Data/SpecialOrders.xnb` | 어떤 퀘스트 타입이 적합한지 테스트 필요 |
| 거스 위스키 납품 퀘스트 | 가능해 보임 | 반복 납품/평판 보상은 필요 | `SpecialOrders.xnb`, `Quests.xnb`, `Saloon.xnb` | 납품 목표 item ID 검증 필요 |
| 미숙성 위스키 아이템 추가 | 가능해 보임 | asset edit 방식 선택 가능 | `Data/Objects.xnb` | 아이콘/색/분류 ID 설계 필요 |
| 완성 위스키 아이템 추가 | 가능해 보임 | asset edit 방식 선택 가능 | `Data/Objects.xnb` | 술/음료 버프/가격 밸런스 필요 |
| 증류기 기계 추가 | 가능해 보임 | 복잡한 입출력은 필요할 수 있음 | `Objects.xnb`, `BigCraftables.xnb`, `CraftingRecipes.xnb`, `Machines.xnb` | big craftable/object 구분 검증 필요 |
| 맥주 3개 입력 -> 미숙성 위스키 1개 출력 | 불확실 | 필요할 수 있음 | `Data/Machines.xnb`, `MachineData.AdditionalConsumedItems` | 데이터만으로 수량 3 소모가 되는지 검증 필요 |
| 오크통 숙성 | 일부 가능 | 필요할 수 있음 | `Data/Machines.xnb`, Cask behavior | Cask 숙성/품질 상승이 데이터화된 범위 확인 필요 |
| 피에르 스케줄 변경 | 가능해 보임 | 동적 재배치면 필요 | `Characters/schedules/Pierre.xnb` | 조건부 스케줄 충돌 가능성 |
| 피에르 상점 인수 이벤트 | 가능해 보임 | 결과 저장/상점 상태 변경은 필요 | `Events/SeedShop.xnb`, `Data/Shops.xnb` | 조자 루트 진행도와 연결 필요 |
| 농장 2호점 관리인 피에르 | 일부 가능 | 필요 | `Farm.xnb`, `Pierre` schedule, `Shops.xnb` | 농장 내 상점 UI/위치 처리 필요 |
| 조자 프랜차이즈 확장 | 일부 가능 | 필요 | `Shops.xnb`, `JojaMart.xnb`, `Town.xnb` | 여러 상점 인수 상태 저장 필요 |
| 마을회관 루트 선거 이벤트 | 가능해 보임 | 결과 저장/후속 반영은 필요 | `Events/Town.xnb`, `CommunityCenter.xnb` | 투표/선거 결과 시스템은 커스텀 필요 |

## 11. 직접 수정 금지 목록

- `.\Content\**\*.xnb`
- `.\Content\Data\*.xnb`
- `.\Content\Data\Events\*.xnb`
- `.\Content\Characters\*.xnb`
- `.\Content\Characters\Dialogue\*.xnb`
- `.\Content\Characters\schedules\*.xnb`
- `.\Content\Portraits\*.xnb`
- `.\Content\Maps\*.xnb`
- `.\Stardew Valley.exe`
- `.\Stardew Valley.dll`
- `.\StardewModdingAPI.exe`
- `.\StardewModdingAPI.dll`
- `.\StardewValley.GameData.dll`
- 원본 이미지, 사운드, 타일시트, 지도, 실행 파일, DLL
- 원본 리소스를 StardewTourism 모드 폴더로 복사하는 행위

모든 변경은 다음 중 하나로 처리해야 한다.

- SMAPI C# 모드에서 `AssetRequested`로 데이터/맵/텍스처를 패치.
- Content Patcher content pack으로 원본 asset을 로드 후 편집.
- 신규 asset은 StardewTourism이 직접 만든 파일만 모드 폴더에 포함.

## 12. 추천 개발 순서

1. 빈 SMAPI 모드 로딩 확인: `StardewTourism` DLL, `manifest.json`, 로그 출력만 구현.
2. 모드 전용 SaveData 설계: `TourismUnlocked`, `TourismReputation`, `RouteType`, `LewisPermitGranted`, `JojaFranchiseLevel`, `PierreRelocated`.
3. 조건 확인 레이어 구현: 3년차 이후, 마을회관 완료, 조자 완료, 버스 수리 여부 확인.
4. 루이스 편지 추가: 해금 후보를 플레이어에게 안내하되, 중복 발송 방지.
5. 루이스 관광 허가 이벤트 추가: 이벤트 후 `TourismUnlocked` 저장.
6. 관광 평판 UI/로그 없는 최소 시스템 구현: 내부 값만 증가/감소.
7. 미숙성 위스키/위스키 아이템 추가: 가격, 카테고리, 아이콘, 번역 키 설계.
8. 증류기 제작법과 기본 기계 추가: 먼저 맥주 1개 입력 테스트, 이후 3개 소모 검증.
9. 오크통 숙성 연결: 미숙성 위스키가 Cask에서 위스키로 숙성되는지 테스트.
10. 거스 위스키 납품 Special Order 추가: 완료 시 평판과 골드 보상.
11. 관광객 NPC 또는 이벤트 방문 구현: 먼저 이벤트형 방문, 이후 실제 NPC 스폰.
12. 루트 분기 확장:
    - 마을회관 루트: 관광조합, 직판장, 선거 이벤트.
    - 조자 루트: 프랜차이즈, 상점 인수, 피에르 재배치.
13. 맵 확장: 안내소/증류소/호텔/농장 2호점은 시스템 안정 후 추가.

## 13. 불확실한 부분과 추가 조사 필요 항목

### 확실히 확인한 것

- Stardew Valley 설치 경로는 `E:\SteamLibrary\steamapps\common\Stardew Valley`이다.
- Stardew Valley 버전은 `1.6.15.24356`이다.
- SMAPI `4.2.1`이 설치되어 있다.
- `StardewModdingAPI.exe`, `Mods`, `Content`, `Content\Data`, `Content\Data\Events`, `Content\Characters\Dialogue`, `Content\Characters\schedules`, `Content\Maps`, `Content\Portraits`가 존재한다.
- 현재 `Mods`에는 `ConsoleCommands`, `SaveBackup`만 있다.
- Content Patcher와 Generic Mod Config Menu는 현재 설치되어 있지 않다.
- 1.6 GameData 문서에 `CharacterData`, `MachineData`, `ObjectData`, `ShopData`, `SpecialOrderData`, `LocationData`, `CropData` 타입이 존재한다.
- `MachineData`에는 input/output, output rules, additional consumed items, output method 관련 구조가 문서화되어 있다.

### 추정한 것

- 신규 NPC, 아이템, 상점, 제작법, 편지, 이벤트의 상당 부분은 Content Patcher 또는 SMAPI asset edit로 추가 가능해 보인다.
- 관광 평판, 루트 타입, 프랜차이즈 진행도, 피에르 재배치 여부는 원본 데이터만으로 안정적으로 저장하기 어렵고 SMAPI SaveData가 적합하다.
- "맥주 3개 -> 미숙성 위스키 1개"는 `MachineData`의 추가 소모 아이템 구조로 가능할 수도 있으나 실제 동작 검증이 필요하다.
- Cask 숙성 확장은 데이터 패치만으로 가능할 수도 있으나 품질 상승/숙성 제한이 하드코딩되어 있으면 SMAPI 보조가 필요하다.

### 아직 모르는 것

- 맥주, 와인, 밀, 케그, 오크통의 정확한 내부 item ID와 machine rule ID.
- Community Center 완료, Joja 완료, 버스 수리 완료를 Content Patcher 조건으로 표현하는 정확한 Game State Query.
- 루이스 약점/팬티 이벤트의 기존 이벤트 ID와 완료 플래그.
- Special Order로 커스텀 위스키 납품을 만들 때 필요한 objective/reward 필드의 실제 예시.
- 피에르를 농장 위치에 배치하고 상점 UI를 여는 가장 충돌 적은 방식.

### 실제 게임 테스트가 필요한 것

- StardewTourism 빈 SMAPI 모드가 이 설치 환경에서 정상 로드되는지.
- Content Patcher 설치 후 1.6 데이터 asset patch가 기대대로 적용되는지.
- `Data/Machines` 패치만으로 증류기 입출력과 3개 소모가 가능한지.
- Cask에 새 아이템을 넣고 숙성/품질 변화가 정상 작동하는지.
- 관광객 NPC를 주말에만 스폰할 때 기존 NPC 스케줄과 충돌하지 않는지.
- 루트 분기 조건이 멀티플레이어, 기존 세이브, 이미 완료한 세이브에서 정상 작동하는지.

이 보고서를 기반으로 다음 CLI/AI/개발자는 StardewTourism 구현 계획을 세울 수 있다. 첫 구현은 원본 Content를 직접 수정하지 않고, SMAPI C# 모드와 Content Patcher 기반 패치를 분리해서 진행하는 것이 안전하다.
