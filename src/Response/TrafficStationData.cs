using System;
using ICities;

namespace RoadMishaps
{
    public class TrafficStationData : SerializableDataExtensionBase
    {
        private const string Key = "RoadMishaps.TrafficStations";

        public override void OnLoadData()
        {
            byte[] data = serializableDataManager.LoadData(Key);
            if (data == null)
            {
                TrafficStations.Clear();
                return;
            }

            ushort[] buildings = new ushort[data.Length / 2];
            for (int i = 0; i < buildings.Length; i++)
            {
                buildings[i] = BitConverter.ToUInt16(data, i * 2);
            }
            TrafficStations.Load(buildings);
        }

        public override void OnSaveData()
        {
            ushort[] buildings = TrafficStations.ToArray();
            if (buildings.Length == 0)
            {
                serializableDataManager.EraseData(Key);
                return;
            }

            byte[] data = new byte[buildings.Length * 2];
            for (int i = 0; i < buildings.Length; i++)
            {
                BitConverter.GetBytes(buildings[i]).CopyTo(data, i * 2);
            }
            serializableDataManager.SaveData(Key, data);
        }
    }
}
