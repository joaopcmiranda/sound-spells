using Sound_Spells.Systems.Plant;
using UnityEngine;

namespace Sound_Spells.UI
{
    public enum GardenTool
    {
        None,
        Plant,
        Shovel,
        Sell
    }

    [RequireComponent(typeof(PlantTool))]
    [RequireComponent(typeof(ShovelTool))]
    [RequireComponent(typeof(SellTool))]
    public class GardenToolManager : MonoBehaviour
    {
        private GardenTool _currentTool = GardenTool.None;
        private PlantTool _plantTool;
        private ShovelTool _shovelTool;
        private SellTool _sellTool;

        public GardenTool CurrentTool => _currentTool;

        private void Awake()
        {
            _plantTool = GetComponent<PlantTool>();
            _shovelTool = GetComponent<ShovelTool>();
            _sellTool = GetComponent<SellTool>();
        }

        public void SetTool(GardenTool tool)
        {
            _currentTool = tool;
        }

        public void ToggleTool(GardenTool tool)
        {
            if (_currentTool == tool)
            {
                SetTool(GardenTool.None);
            }
            else
            {
                SetTool(tool);
            }
        }


        public void OnPlotClicked(PlantPlot plot)
        {
            switch (_currentTool)
            {
                case GardenTool.Plant:
                    _plantTool.OnPlotClicked(plot);
                    break;
                case GardenTool.Shovel:
                    _shovelTool.OnPlotClicked(plot);
                    break;
                case GardenTool.Sell:
                    _sellTool.OnPlotClicked(plot);
                    break;
                case GardenTool.None:
                    break;
            }
        }
    }
}
