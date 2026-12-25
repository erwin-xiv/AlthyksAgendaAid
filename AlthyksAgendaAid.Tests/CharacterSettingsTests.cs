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
