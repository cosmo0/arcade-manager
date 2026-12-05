using ArcadeManager.Core.Models.Actions;
using ArcadeManager.Core.Models.Roms;
using ArcadeManager.Core.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ArcadeManager.Core.IntegrationTests;

public class DatCheckerTests : BaseIntegrationTest
{
    private readonly DatChecker sut;

    public DatCheckerTests()
    {
        sut = new(fs, csvFile, datFile);
    }

    [Fact]
    public async Task CheckDat_changes_type()
    {
        // arrange
        var options = new RomsActionCheckDat
        {
            DatFile = "mame268",
            Romset = GetTestPath("romset_real"),
            ChangeType = true,
            TargetFolder = GetTestPath("roms", "checkdat_changetype_output")
        };

        CleanupFolder(options.TargetFolder);

        // act
        await sut.CheckDat(options, messageHandler);

        // assert
        A.CallTo(() => messageHandler.ProgressError(A<Exception>._)).MustNotHaveHappened();
        await AssertFoldersAreIdentical(GetTestPath("roms", "checkdat_changetype_output"), GetTestPath("roms", "checkdat_changetype_expected"), true);
    }

    [Fact]
    public async Task CheckDat_checks_dat()
    {
        // arrange
        var options = new RomsActionCheckDat
        {
            DatFile = "mame268",
            Romset = GetTestPath("romset_real"),
            ChangeType = false,
            TargetFolder = GetTestPath("roms", "checkdat_output")
        };

        CleanupFolder(options.TargetFolder);

        var errorsGames = new Dictionary<string, ErrorReason>();
        var errorsRoms = new Dictionary<string, ErrorReason>();
        A.CallTo(() => messageHandler.ProgressProcessed(A<GameRom>._)).Invokes((GameRom g) =>
        {
            if (g.HasError) { errorsGames.Add(g.Name, g.ErrorReason); }
            foreach (var r in g.RomFiles)
            {
                if (r.HasError) { errorsRoms.Add($"{g.Name}.{r.Name}", r.ErrorReason); }
            }
        });

        // act
        await sut.CheckDat(options, messageHandler);

        // assert
        errorsGames.Should().HaveCount(3);
        errorsGames.Keys.Should().BeEquivalentTo("alienar", "spectar", "starfire");
        errorsRoms.Should().HaveCount(22);
        errorsRoms.Keys.Should().Contain("alienar.aarom01");
        errorsRoms["alienar.aarom01"].Should().Be(ErrorReason.MissingFile);
    }
}