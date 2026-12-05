using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiPoker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAreasXpStatisticsAndJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HandResults_PersonaId",
                table: "HandResults");

            migrationBuilder.EnsureSchema(
                name: "jobs");

            migrationBuilder.EnsureSchema(
                name: "stats");

            migrationBuilder.AddColumn<string>(
                name: "AllowedPersonaTypes",
                table: "Tables",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "AreaId",
                table: "Tables",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "MaximumLevel",
                table: "Tables",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MinimumAccountCredits",
                table: "Tables",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumLevel",
                table: "Tables",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AllTimeXp",
                table: "Personas",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CurrentXp",
                table: "Personas",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "Personas",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "Version",
                table: "Personas",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StatisticsProcessedUtc",
                table: "Hands",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AmountWon",
                table: "HandResults",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid>(
                name: "AreaId",
                table: "HandResults",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<bool>(
                name: "EarnsXp",
                table: "HandResults",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "GameTypeId",
                table: "HandResults",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<bool>(
                name: "IsRolledUp",
                table: "HandResults",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsWinner",
                table: "HandResults",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "OpponentAverageLevel",
                table: "HandResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "PersonaLevel",
                table: "HandResults",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PlayersAtEnd",
                table: "HandResults",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PlayersAtStart",
                table: "HandResults",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "PotTotal",
                table: "HandResults",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "SeatNumber",
                table: "HandResults",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DisabledUtc",
                table: "Accounts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDisabled",
                table: "Accounts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Areas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EarnsXp = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Areas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BackgroundJobs",
                schema: "jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ParameterKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ParameterJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DeduplicationKey = table.Column<string>(type: "nvarchar(210)", maxLength: 210, nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RunAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LatestRunAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    BackoffSeconds = table.Column<int>(type: "int", nullable: false),
                    RequestCount = table.Column<int>(type: "int", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    MaximumAttempts = table.Column<int>(type: "int", nullable: false),
                    LockedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LockedUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    StartedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    RecurringJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BackgroundJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PersonaBadges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BadgeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AwardedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonaBadges", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PersonaGameStatistics",
                schema: "stats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AreaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastHandUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    HandsPlayed = table.Column<int>(type: "int", nullable: false),
                    HandsWon = table.Column<int>(type: "int", nullable: false),
                    HandsLost = table.Column<int>(type: "int", nullable: false),
                    SumPotSize = table.Column<long>(type: "bigint", nullable: false),
                    SumAmountWon = table.Column<long>(type: "bigint", nullable: false),
                    SumNetCredits = table.Column<long>(type: "bigint", nullable: false),
                    SumPlayersAtStart = table.Column<long>(type: "bigint", nullable: false),
                    SumPlayersAtEnd = table.Column<long>(type: "bigint", nullable: false),
                    LargestPotWon = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonaGameStatistics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PersonaPeriodStatistics",
                schema: "stats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AreaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    HandsPlayed = table.Column<int>(type: "int", nullable: false),
                    HandsWon = table.Column<int>(type: "int", nullable: false),
                    HandsLost = table.Column<int>(type: "int", nullable: false),
                    SumPotSize = table.Column<long>(type: "bigint", nullable: false),
                    SumAmountWon = table.Column<long>(type: "bigint", nullable: false),
                    SumNetCredits = table.Column<long>(type: "bigint", nullable: false),
                    SumPlayersAtStart = table.Column<long>(type: "bigint", nullable: false),
                    SumPlayersAtEnd = table.Column<long>(type: "bigint", nullable: false),
                    LargestPotWon = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonaPeriodStatistics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PersonaXpDailies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonaXpDailies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RecurringJobs",
                schema: "jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    JobType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CronExpression = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    NextRunUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastRunUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TableSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TableId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TotalBoughtIn = table.Column<long>(type: "bigint", nullable: false),
                    CashedOut = table.Column<long>(type: "bigint", nullable: false),
                    HandsPlayed = table.Column<int>(type: "int", nullable: false),
                    SumOfOpponentAverageLevels = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TableSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TexasHoldemHandFacts",
                schema: "stats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HandId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AreaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompletedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    IsRolledUp = table.Column<bool>(type: "bit", nullable: false),
                    HandsDealt = table.Column<int>(type: "int", nullable: false),
                    VoluntarilyEntered = table.Column<int>(type: "int", nullable: false),
                    SawFlop = table.Column<int>(type: "int", nullable: false),
                    SawTurn = table.Column<int>(type: "int", nullable: false),
                    SawRiver = table.Column<int>(type: "int", nullable: false),
                    WentToShowdown = table.Column<int>(type: "int", nullable: false),
                    ActedPreFlop = table.Column<int>(type: "int", nullable: false),
                    ActedFlop = table.Column<int>(type: "int", nullable: false),
                    ActedTurn = table.Column<int>(type: "int", nullable: false),
                    ActedRiver = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedPreFlop = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedFlop = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedTurn = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedRiver = table.Column<int>(type: "int", nullable: false),
                    ActionsTaken = table.Column<int>(type: "int", nullable: false),
                    Checks = table.Column<int>(type: "int", nullable: false),
                    Folds = table.Column<int>(type: "int", nullable: false),
                    FacedRaisePreFlop = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaisePreFlop = table.Column<int>(type: "int", nullable: false),
                    FacedRaiseFlop = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaiseFlop = table.Column<int>(type: "int", nullable: false),
                    FacedRaiseTurn = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaiseTurn = table.Column<int>(type: "int", nullable: false),
                    FacedRaiseRiver = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaiseRiver = table.Column<int>(type: "int", nullable: false),
                    CalledOnTurn = table.Column<int>(type: "int", nullable: false),
                    ChasedRiver = table.Column<int>(type: "int", nullable: false),
                    HandsWon = table.Column<int>(type: "int", nullable: false),
                    WonWithoutShowdown = table.Column<int>(type: "int", nullable: false),
                    WonWithoutBestHand = table.Column<int>(type: "int", nullable: false),
                    NetChips = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TexasHoldemHandFacts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TexasHoldemPeriodStatistics",
                schema: "stats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AreaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    HandsDealt = table.Column<int>(type: "int", nullable: false),
                    VoluntarilyEntered = table.Column<int>(type: "int", nullable: false),
                    SawFlop = table.Column<int>(type: "int", nullable: false),
                    SawTurn = table.Column<int>(type: "int", nullable: false),
                    SawRiver = table.Column<int>(type: "int", nullable: false),
                    WentToShowdown = table.Column<int>(type: "int", nullable: false),
                    ActedPreFlop = table.Column<int>(type: "int", nullable: false),
                    ActedFlop = table.Column<int>(type: "int", nullable: false),
                    ActedTurn = table.Column<int>(type: "int", nullable: false),
                    ActedRiver = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedPreFlop = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedFlop = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedTurn = table.Column<int>(type: "int", nullable: false),
                    BetOrRaisedRiver = table.Column<int>(type: "int", nullable: false),
                    ActionsTaken = table.Column<int>(type: "int", nullable: false),
                    Checks = table.Column<int>(type: "int", nullable: false),
                    Folds = table.Column<int>(type: "int", nullable: false),
                    FacedRaisePreFlop = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaisePreFlop = table.Column<int>(type: "int", nullable: false),
                    FacedRaiseFlop = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaiseFlop = table.Column<int>(type: "int", nullable: false),
                    FacedRaiseTurn = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaiseTurn = table.Column<int>(type: "int", nullable: false),
                    FacedRaiseRiver = table.Column<int>(type: "int", nullable: false),
                    FoldedToRaiseRiver = table.Column<int>(type: "int", nullable: false),
                    CalledOnTurn = table.Column<int>(type: "int", nullable: false),
                    ChasedRiver = table.Column<int>(type: "int", nullable: false),
                    HandsWon = table.Column<int>(type: "int", nullable: false),
                    WonWithoutShowdown = table.Column<int>(type: "int", nullable: false),
                    WonWithoutBestHand = table.Column<int>(type: "int", nullable: false),
                    NetChips = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TexasHoldemPeriodStatistics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "XpAwards",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseAmount = table.Column<int>(type: "int", nullable: false),
                    Multiplier = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PersonaLevel = table.Column<int>(type: "int", nullable: false),
                    OpponentAverageLevel = table.Column<double>(type: "float", nullable: false),
                    RuleVersion = table.Column<int>(type: "int", nullable: false),
                    AwardedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XpAwards", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tables_AreaId",
                table: "Tables",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_Personas_Level_CurrentXp",
                table: "Personas",
                columns: new[] { "Level", "CurrentXp" });

            migrationBuilder.CreateIndex(
                name: "IX_HandResults_PersonaId_GameTypeId_AreaId_CreatedUtc",
                table: "HandResults",
                columns: new[] { "PersonaId", "GameTypeId", "AreaId", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_HandResults_PersonaId_IsRolledUp",
                table: "HandResults",
                columns: new[] { "PersonaId", "IsRolledUp" });

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobs_CreatedUtc",
                schema: "jobs",
                table: "BackgroundJobs",
                column: "CreatedUtc");

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobs_DeduplicationKey",
                schema: "jobs",
                table: "BackgroundJobs",
                column: "DeduplicationKey",
                unique: true,
                filter: "DeduplicationKey IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobs_Status_CompletedUtc",
                schema: "jobs",
                table: "BackgroundJobs",
                columns: new[] { "Status", "CompletedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobs_Status_RunAtUtc",
                schema: "jobs",
                table: "BackgroundJobs",
                columns: new[] { "Status", "RunAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonaBadges_PersonaId_AwardedUtc",
                table: "PersonaBadges",
                columns: new[] { "PersonaId", "AwardedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonaGameStatistics_GameTypeId_LargestPotWon",
                schema: "stats",
                table: "PersonaGameStatistics",
                columns: new[] { "GameTypeId", "LargestPotWon" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonaGameStatistics_GameTypeId_SumNetCredits",
                schema: "stats",
                table: "PersonaGameStatistics",
                columns: new[] { "GameTypeId", "SumNetCredits" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonaGameStatistics_PersonaId_GameTypeId_AreaId",
                schema: "stats",
                table: "PersonaGameStatistics",
                columns: new[] { "PersonaId", "GameTypeId", "AreaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonaPeriodStatistics_PeriodType_PeriodStart_GameTypeId_LargestPotWon",
                schema: "stats",
                table: "PersonaPeriodStatistics",
                columns: new[] { "PeriodType", "PeriodStart", "GameTypeId", "LargestPotWon" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonaPeriodStatistics_PeriodType_PeriodStart_GameTypeId_SumNetCredits",
                schema: "stats",
                table: "PersonaPeriodStatistics",
                columns: new[] { "PeriodType", "PeriodStart", "GameTypeId", "SumNetCredits" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonaPeriodStatistics_PersonaId_GameTypeId_AreaId_PeriodType_PeriodStart",
                schema: "stats",
                table: "PersonaPeriodStatistics",
                columns: new[] { "PersonaId", "GameTypeId", "AreaId", "PeriodType", "PeriodStart" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonaXpDailies_PersonaId_Day",
                table: "PersonaXpDailies",
                columns: new[] { "PersonaId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecurringJobs_Name",
                schema: "jobs",
                table: "RecurringJobs",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TableSessions_PersonaId",
                table: "TableSessions",
                column: "PersonaId");

            migrationBuilder.CreateIndex(
                name: "IX_TableSessions_TableId_PersonaId_EndedUtc",
                table: "TableSessions",
                columns: new[] { "TableId", "PersonaId", "EndedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TexasHoldemHandFacts_HandId_PersonaId",
                schema: "stats",
                table: "TexasHoldemHandFacts",
                columns: new[] { "HandId", "PersonaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TexasHoldemHandFacts_PersonaId_GameTypeId_AreaId_Day",
                schema: "stats",
                table: "TexasHoldemHandFacts",
                columns: new[] { "PersonaId", "GameTypeId", "AreaId", "Day" });

            migrationBuilder.CreateIndex(
                name: "IX_TexasHoldemHandFacts_PersonaId_IsRolledUp",
                schema: "stats",
                table: "TexasHoldemHandFacts",
                columns: new[] { "PersonaId", "IsRolledUp" });

            migrationBuilder.CreateIndex(
                name: "IX_TexasHoldemPeriodStatistics_PersonaId_GameTypeId_AreaId_PeriodType_PeriodStart",
                schema: "stats",
                table: "TexasHoldemPeriodStatistics",
                columns: new[] { "PersonaId", "GameTypeId", "AreaId", "PeriodType", "PeriodStart" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_XpAwards_PersonaId_AwardedUtc",
                table: "XpAwards",
                columns: new[] { "PersonaId", "AwardedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_XpAwards_PersonaId_Reason_SourceId",
                table: "XpAwards",
                columns: new[] { "PersonaId", "Reason", "SourceId" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO [Areas] ([Id], [Type], [Name], [EarnsXp], [IsActive], [CreatedUtc])
                SELECT '2d8f6c1a-7b3e-4c59-9a10-5e4b7c3d0001', 'Public', 'Public', 1, 1, SYSDATETIMEOFFSET()
                WHERE NOT EXISTS (
                  SELECT 1
                  FROM [Areas]
                  WHERE [Id] = '2d8f6c1a-7b3e-4c59-9a10-5e4b7c3d0001'
                );

                UPDATE [Tables]
                SET
                  [AreaId] = '2d8f6c1a-7b3e-4c59-9a10-5e4b7c3d0001',
                  [AllowedPersonaTypes] = 'Any'
                WHERE [AreaId] = '00000000-0000-0000-0000-000000000000';

                UPDATE [Results]
                SET
                  [AreaId] = [Tables].[AreaId],
                  [GameTypeId] = [Tables].[GameTypeId],
                  [EarnsXp] = 1
                FROM [HandResults] AS [Results]
                  INNER JOIN [Tables] ON [Tables].[Id] = [Results].[TableId]
                WHERE [Results].[AreaId] = '00000000-0000-0000-0000-000000000000';
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_Tables_Areas_AreaId",
                table: "Tables",
                column: "AreaId",
                principalTable: "Areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tables_Areas_AreaId",
                table: "Tables");

            migrationBuilder.DropTable(
                name: "Areas");

            migrationBuilder.DropTable(
                name: "BackgroundJobs",
                schema: "jobs");

            migrationBuilder.DropTable(
                name: "PersonaBadges");

            migrationBuilder.DropTable(
                name: "PersonaGameStatistics",
                schema: "stats");

            migrationBuilder.DropTable(
                name: "PersonaPeriodStatistics",
                schema: "stats");

            migrationBuilder.DropTable(
                name: "PersonaXpDailies");

            migrationBuilder.DropTable(
                name: "RecurringJobs",
                schema: "jobs");

            migrationBuilder.DropTable(
                name: "TableSessions");

            migrationBuilder.DropTable(
                name: "TexasHoldemHandFacts",
                schema: "stats");

            migrationBuilder.DropTable(
                name: "TexasHoldemPeriodStatistics",
                schema: "stats");

            migrationBuilder.DropTable(
                name: "XpAwards");

            migrationBuilder.DropIndex(
                name: "IX_Tables_AreaId",
                table: "Tables");

            migrationBuilder.DropIndex(
                name: "IX_Personas_Level_CurrentXp",
                table: "Personas");

            migrationBuilder.DropIndex(
                name: "IX_HandResults_PersonaId_GameTypeId_AreaId_CreatedUtc",
                table: "HandResults");

            migrationBuilder.DropIndex(
                name: "IX_HandResults_PersonaId_IsRolledUp",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "AllowedPersonaTypes",
                table: "Tables");

            migrationBuilder.DropColumn(
                name: "AreaId",
                table: "Tables");

            migrationBuilder.DropColumn(
                name: "MaximumLevel",
                table: "Tables");

            migrationBuilder.DropColumn(
                name: "MinimumAccountCredits",
                table: "Tables");

            migrationBuilder.DropColumn(
                name: "MinimumLevel",
                table: "Tables");

            migrationBuilder.DropColumn(
                name: "AllTimeXp",
                table: "Personas");

            migrationBuilder.DropColumn(
                name: "CurrentXp",
                table: "Personas");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Personas");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Personas");

            migrationBuilder.DropColumn(
                name: "StatisticsProcessedUtc",
                table: "Hands");

            migrationBuilder.DropColumn(
                name: "AmountWon",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "AreaId",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "EarnsXp",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "GameTypeId",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "IsRolledUp",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "IsWinner",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "OpponentAverageLevel",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "PersonaLevel",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "PlayersAtEnd",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "PlayersAtStart",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "PotTotal",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "SeatNumber",
                table: "HandResults");

            migrationBuilder.DropColumn(
                name: "DisabledUtc",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "IsDisabled",
                table: "Accounts");

            migrationBuilder.CreateIndex(
                name: "IX_HandResults_PersonaId",
                table: "HandResults",
                column: "PersonaId");
        }
    }
}
