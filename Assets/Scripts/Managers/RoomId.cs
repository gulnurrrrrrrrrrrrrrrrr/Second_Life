namespace SecondLife
{
    /// <summary>
    /// Identifies each room of the house.
    /// The enum NAME (e.g. "Kitchen") is used as the key in save.json, so once players
    /// have save files: don't rename existing entries, only add new ones at the end.
    /// </summary>
    public enum RoomId
    {
        LivingRoom = 0,
        Kitchen = 1,
        Bathroom = 2,
        Bedroom = 3,
    }
}
