using UnityEngine;

public class SpecialTiles : MonoBehaviour
{
    [SerializeField]
    private TileLayout Map;

    [SerializeField]
    private TileGenerator Generator;

    public void CheckForElevator(int x, int y)
    {
        TileData Tile = Map.GetTileAt(x, y);

        if (Tile == null)
            return;

        if (Generator.WaitingForPlacement)
            return;

        if (Tile.Id == "Tile_031")
        {
            if (Map.ForceTile(x, y))
            {
                print("Elevator activated!");
            }
        }
    }
}