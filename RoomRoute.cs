using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace BaliDesktop
{
    sealed class RoomRoute
    {
        static readonly Point Junction=new Point(.455,.455);
        static readonly Point South=new Point(.475,.92);
        static readonly Point GardenAisle=new Point(.745,.455);
        readonly Point[] screen;
        public readonly double Distance;

        public static Point Foot(RoomZone zone)
        {
            var p=Tile(zone);
            return LivingRoomArt.Floor(p.X,p.Y);
        }
        static Point Tile(RoomZone zone)
        {
            switch(zone)
            {
                case RoomZone.Bed:return new Point(.455,.735);
                case RoomZone.Desk:return new Point(.64,.447);
                case RoomZone.Station:return new Point(.76,.60);
                case RoomZone.Game:return new Point(.55,.72);
                case RoomZone.Window:return new Point(.17,.46);
                case RoomZone.Garden:return new Point(.755,.31);
                case RoomZone.Shelf:return new Point(.27,.22);
                case RoomZone.Explore:return new Point(.77,.92);
                default:return Junction;
            }
        }
        internal static IEnumerable<Point> Tiles(RoomZone from,RoomZone to)
        {
            yield return Tile(from);
            if(from==RoomZone.Explore)yield return South;
            if(from==RoomZone.Garden)yield return GardenAisle;
            yield return Junction;
            if(to==RoomZone.Explore)yield return South;
            if(to==RoomZone.Garden)yield return GardenAisle;
            yield return Tile(to);
        }
        public RoomRoute(RoomZone from,RoomZone to,RoomStudy study=RoomStudy.Taller)
        {
            if(study!=RoomStudy.Taller){
                var start=RoomPlates.Anchor(study,from);var end=RoomPlates.Anchor(study,to);
                screen=new[]{start,new Point(start.X,Math.Max(start.Y,242)),new Point(end.X,Math.Max(end.Y,242)),end};
            }
            else screen=Tiles(from,to).Select(p=>LivingRoomArt.Floor(p.X,p.Y)).ToArray();
            for(int i=1;i<screen.Length;i++)Distance+=(screen[i]-screen[i-1]).Length;
        }
        public Point At(double travelled,out double heading)
        {
            travelled=Math.Max(0,travelled);
            heading=0;
            for(int i=1;i<screen.Length;i++)
            {
                var movement=screen[i]-screen[i-1];
                double length=movement.Length;
                if(length<.01)continue;
                heading=Math.Max(-1,Math.Min(1,movement.X/length));
                if(travelled<=length)return screen[i-1]+movement*(travelled/length);
                travelled-=length;
            }
            return screen[screen.Length-1];
        }
    }
}
