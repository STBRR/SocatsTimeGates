namespace TimeGates;

/// <param name="Key">Name used in config.json, never change it</param>
/// <param name="Name">What the player is waiting for</param>
/// <param name="DefaultMinutes">SPT 5.0 value</param>
/// <param name="TargetIds">Waits: the quest that opens after the wait. Crafts: the hideout recipes</param>
public record TimeGate(string Key, string Chapter, string Name, double DefaultMinutes, params string[] TargetIds)
{
    public string? Note { get; init; }
}

/// <summary>Every time gate in the story, in chapter order</summary>
public static class TimeGateCatalog
{
    private const string FallingSkies = "Falling Skies";
    private const string Ticket = "The Ticket";
    private const string Batya = "Batya";
    private const string Unheard = "The Unheard";
    private const string AlreadyHere = "They Are Already Here";
    private const string Labyrinth = "The Labyrinth";

    public static readonly IReadOnlyList<TimeGate> Waits =
    [
        new("fallingSkies_therapistInfo", FallingSkies, "Information from Therapist", 25, "68b58c2745550ec0f408ee56")
            { Note = "After paying her" },
        new("fallingSkies_praporFlashDrive", FallingSkies, "Information from Prapor (G-Wagon flash drive)", 25, "678f9df57252f8f0ae02f2d6")
            { Note = "After handing over the flash drive" },
        new("fallingSkies_praporFlightRecorder", FallingSkies, "Information from Prapor (flight recorder)", 135, "679cdd71af268e67ff086be8")
            { Note = "After handing over the toolsets, circuit boards and batteries" },
        new("fallingSkies_praporTranscript", FallingSkies, "Information from Prapor (flight crew's transcript)", 25, "679cdee4ce3a208fee0ad657")
            { Note = "After handing over the transcript and Elektronik's flash drive" },
        new("theTicket_kermanReachesOut", Ticket, "Mr. Kerman to reach out", 135, "67bc646c6e34475fea09d2a5"),
        new("theTicket_mechanicResponse", Ticket, "Response from Mechanic", 660, "67bc9eda1d99d6ebe5014b65"),
        new("theTicket_kermanEvidenceLead", Ticket, "Mr. Kerman to have a lead on TerraGroup evidence", 2880, "690936935d66e27c220e8feb")
            { Note = "Optional hint while you collect evidence" },
        new("theTicket_kermanContact", Ticket, "Mr. Kerman's trusted contact to get in touch", 1290, "68ea9b0b8bfb4ae0aa04ddf9")
            { Note = "Kerman route" },
        new("theTicket_praporHashCodes", Ticket, "Info from Prapor (updated hash codes)", 1290, "68ec01b3a97b336a99013e24")
            { Note = "Prapor route" },
        new("batya_voevodaReachesOut", Batya, "Voevoda to reach out", 330, "68caba3b09dc3189010e49cc"),
        new("batya_lightkeeperDocuments", Batya, "Lightkeeper to prepare the documents on The Unheard", 480, "68caba4119f13a8d1b0ad3ac"),
        new("theUnheard_elektronikNews", Unheard, "News from Elektronik", 330, "68ee528e14656881d50657bf")
            { Note = "No wait if Mr. Kerman is already unlocked" },
        new("theLabyrinth_jaegerKeycards", Labyrinth, "Jaeger to gather the keycards", 960, "68e3a3d2ff05916c250a898b"),
    ];

    public static readonly IReadOnlyList<TimeGate> Crafts =
    [
        new("theTicket_craftArmoredCase", Ticket, "Unlock the armored case", 1500, "67bc88ec4e7dbc3aa2024321"),
        new("theTicket_craftKruglovKeycard", Ticket, "Activated Kruglov's RFID keycard", 1410, "67bc980c3c4c5942cb0ac53f"),
        new("theTicket_craftBlueFolders", Ticket, "TerraGroup \"Blue Folders\" materials", 660, "67da02e9078f1947650d7bb8")
            { Note = "Optional, can also be found in raid" },
        new("theTicket_craftTopographicIntel", Ticket, "Military flash drive with topographic intel", 360, "67c882409564fee332097c3e"),
        new("theTicket_craftKermanKeycard", Ticket, "RFID keycard with Mr. Kerman's hash codes", 330, "67bdfb12884b40ea9d08b5c9")
            { Note = "Kerman route" },
        new("theTicket_craftPraporKeycard", Ticket, "RFID keycard with Prapor's hash codes", 330, "67c86b2828d3adac2e09a16e")
            { Note = "Prapor route" },
        new("batya_craftMoremanTape1", Batya, "Moreman's audio tape #1", 330, "68dbdd31cbbef1fa710f5311"),
        new("batya_craftMoremanTape2", Batya, "Moreman's audio tape #2", 330, "68dbddc362392833810125f7"),
        new("theUnheard_craftHardDrivePrintout", Unheard, "Hard drive printout", 330, "690a89f3f986495a06051d5b"),
        new("theUnheard_craftDecryptedFlashDrive", Unheard, "Decrypted Sliderkey flash drive marked with A.P.", 330, "690a8dac7c24a3e1eb052b5d"),
        new("theUnheard_craftApartmentKeycard", Unheard, "Keycard for A.P.'s apartment lock", 165,
            "68ef997596921a3bf70d6196", "68ef997a4fc35ae00505dcf2", "68ef997d16e4ed785f0fc18e")
            { Note = "Applies to the blue, red and green keycard" },
        new("theyAreAlreadyHere_craftArshavinPass", AlreadyHere, "Restored KORD Arshavin K. pass", 210, "68fe55248312b42f5f02129a"),
    ];
}
