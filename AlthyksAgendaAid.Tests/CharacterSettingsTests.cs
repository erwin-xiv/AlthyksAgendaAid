using System.Collections.Generic;
using Newtonsoft.Json;
using Xunit;

namespace AlthyksAgendaAid.Tests;

/// <remarks>Configuration itself implements a Dalamud interface and cannot be loaded here, so the logic is tested on its parts.</remarks>
public class CharacterSettingsTests
{
    [Fact]
    public void UnknownCharacter_GetsTheDefault() =>
        Assert.Equal(CharacterSettings.DefaultAlarmSound, CharacterSettings.AlarmSoundOf(new Dictionary<ulong, CharacterSettings>(), 42));

    [Fact]
    public void Setting_IsStoredPerCharacter()
    {
        var characters = new Dictionary<ulong, CharacterSettings>
        {
            [1] = new() { AlarmSound = true },
            [2] = new() { AlarmSound = false },
        };

        Assert.True(CharacterSettings.AlarmSoundOf(characters, 1));
        Assert.False(CharacterSettings.AlarmSoundOf(characters, 2));
        Assert.Equal(CharacterSettings.DefaultAlarmSound, CharacterSettings.AlarmSoundOf(characters, 3));
    }

    [Fact]
    public void Setting_SurvivesSerialization()
    {
        var characters = new Dictionary<ulong, CharacterSettings> { [18014398509481984] = new() { AlarmSound = true } };
        var restored = JsonConvert.DeserializeObject<Dictionary<ulong, CharacterSettings>>(JsonConvert.SerializeObject(characters))!;
        Assert.True(CharacterSettings.AlarmSoundOf(restored, 18014398509481984));
    }
}

public class AlarmSoundNumberTests
{
    [Fact]
    public void UnknownCharacter_GetsDefaultNumber() =>
        Assert.Equal(6, CharacterSettings.AlarmSoundNumberOf(new Dictionary<ulong, CharacterSettings>(), 1));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(16, 16)]
    [InlineData(0, 1)]
    [InlineData(99, 16)]
    [InlineData(-5, 1)]
    public void StoredNumber_IsClampedToValidRange(int stored, int expected)
    {
        var characters = new Dictionary<ulong, CharacterSettings> { [1] = new() { AlarmSoundNumber = stored } };
        Assert.Equal(expected, CharacterSettings.AlarmSoundNumberOf(characters, 1));
    }

    [Fact]
    public void NumberIsPerCharacter_AndSurvivesSerialization()
    {
        var characters = new Dictionary<ulong, CharacterSettings>
        {
            [1] = new() { AlarmSoundNumber = 3 },
            [2] = new() { AlarmSoundNumber = 12 },
        };
        var restored = JsonConvert.DeserializeObject<Dictionary<ulong, CharacterSettings>>(JsonConvert.SerializeObject(characters))!;
        Assert.Equal(3, CharacterSettings.AlarmSoundNumberOf(restored, 1));
        Assert.Equal(12, CharacterSettings.AlarmSoundNumberOf(restored, 2));
    }

    [Fact]
    public void OlderSettingsWithoutNumber_GetDefault()
    {
        var restored = JsonConvert.DeserializeObject<CharacterSettings>("{\"AlarmSound\":true}")!;
        Assert.Equal(6, restored.AlarmSoundNumber);
    }
}
