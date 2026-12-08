using System;
using System.Collections.Generic;
using CapitalBuilder.Economy;
using UnityEngine;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public static class CatalogArt
    {
        // Row order of the eight-column Tabler atlas (license in Resources).
        enum Tile
        {
            Car,Suv,Axle,Wheel,Mercedes,Garage,Warehouse,Highrise,
            Airport,Takeoff,Plane,Helicopter,Drone,Motorboat,Sail,Ship,
            Anchor,Buoy,Estate,Home,Cottage,Castle,Beach,Phone,
            SmartPhone,Desktop,Laptop,Gamepad,VR,Gearbox,Watch,Diamond,
            Gems,Coin,Book,Camera,Guitar,Photo,Brush,Palette,
            Frame,Crystal,Sculpture,Apple,Windows,Tesla,Amazon,Google,
            Meta,Amd,Netflix,Yandex,Chip,Database,Bottle,Fuel,
            Bank,Factory,Chart
        }
        static readonly Tile[][] Goods={
            new[]{Tile.Car,Tile.Car,Tile.Car,Tile.Wheel,Tile.Mercedes,Tile.Wheel,Tile.Gearbox,Tile.Wheel,Tile.Gearbox,Tile.Car},
            new[]{Tile.Garage,Tile.Garage,Tile.Warehouse,Tile.Warehouse,Tile.Estate,Tile.Highrise},
            new[]{Tile.Takeoff,Tile.Helicopter,Tile.Plane,Tile.Takeoff,Tile.Takeoff,Tile.Plane},
            new[]{Tile.Warehouse,Tile.Warehouse,Tile.Airport,Tile.Airport},
            new[]{Tile.Motorboat,Tile.Motorboat,Tile.Sail,Tile.Sail,Tile.Ship,Tile.Ship},
            new[]{Tile.Buoy,Tile.Anchor,Tile.Anchor,Tile.Estate},
            new[]{Tile.Home,Tile.Estate,Tile.Cottage,Tile.Highrise,Tile.Castle,Tile.Estate,Tile.Beach},
            new[]{Tile.Phone,Tile.Phone,Tile.SmartPhone,Tile.Camera,Tile.SmartPhone,Tile.Desktop,Tile.Laptop,Tile.Desktop,
                Tile.Gamepad,Tile.Desktop,Tile.Wheel,Tile.VR,Tile.Watch,Tile.Watch,Tile.Watch,Tile.Gems,Tile.Gems,
                Tile.Diamond,Tile.Diamond,Tile.Coin,Tile.Book,Tile.Camera,Tile.Guitar,Tile.Frame,Tile.Brush,Tile.Palette,
                Tile.Photo,Tile.Sculpture,Tile.Crystal,Tile.Sculpture}
        };
        static readonly Dictionary<string,Tile> Companies=new Dictionary<string,Tile>{
            {"AAPL",Tile.Apple},{"NVDA",Tile.Chip},{"MSFT",Tile.Windows},{"TSLA",Tile.Tesla},{"AMZN",Tile.Amazon},
            {"GOOGL",Tile.Google},{"META",Tile.Meta},{"AMD",Tile.Amd},{"INTC",Tile.Chip},{"KO",Tile.Bottle},
            {"NFLX",Tile.Netflix},{"SBER",Tile.Bank},{"GAZP",Tile.Factory},{"LKOH",Tile.Fuel},{"YDEX",Tile.Yandex}
        };
        static Texture2D atlas;
        public static void Product(Transform parent,float x,float y,float size,Product product)
        {
            int digit=0;while(digit<product.Id.Length && !char.IsDigit(product.Id[digit]))digit++;
            var group=Goods[(int)product.Group];
            int index=int.TryParse(product.Id.Substring(digit),out int n)?n-1:-1;
            Place(parent,x,y,size,index>=0&&index<group.Length?group[index]:Tile.Chart);
        }
        public static void Company(Transform parent,float x,float y,float size,string symbol)=>
            Place(parent,x,y,size,Companies.TryGetValue(symbol,out var tile)?tile:Tile.Chart);
        static void Place(Transform parent,float x,float y,float size,Tile tile)
        {
            if(!atlas)atlas=Resources.Load<Texture2D>("CapitalGoodsAtlas");
            var image=Box(parent,tile.ToString(),x,y,size,size).gameObject.AddComponent<RawImage>();
            image.texture=atlas;image.raycastTarget=false;
            int i=(int)tile;
            image.uvRect=new Rect(i%8/8f,(7-i/8)/8f,.125f,.125f);
        }
    }
}
