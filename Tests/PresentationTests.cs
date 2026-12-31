using System;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class PresentationTests
    {
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        public static void CursorTransitionsDiscardStaleMotion()
        {
            var a=new LookControl();
            Check(!a.Sync(false,true,false),"title");
            foreach(int reason in new[]{0,1,2})
            {
                Check(a.Sync(true,true,false),"lock");
                a.Motion(800,-250);
                a.Consume(3,out double x,out double y);
                Check(x==0 && y==0,"warp");
                a.Motion(20,-4);a.Motion(-10,6);a.Consume(3,out x,out y);
                Check(Math.Abs(x-1.35)<1e-6&&Math.Abs(y-.27)<1e-6,"motion");
                a.Motion(10,10);
                Check(a.Sync(reason!=0,reason!=1,reason==2)&&!a.Captured,"release");
                a.Motion(500,500);a.Consume(3,out x,out y);
                Check(x==0 && y==0,"stale");
            }
        }
        public static void DaylightFollowsWeatherAndClock()
        {
            var sun=new Daylight(720,"晴",false);var storm=new Daylight(720,"雷雨",false);
            var night=new Daylight(1200,"晴",false);var room=new Daylight(720,"晴",true);
            Check(sun.Sun>storm.Sun && sun.Shadow>storm.Shadow,"clouds");
            Check(night.Sun==0 && night.Shadow==0 && night.Lamps==1,"night");
            Check(room.Sun==0 && room.Lamps==1,"room");
            Check(new Daylight(470,"晴",false).Azimuth<0 && new Daylight(1020,"晴",false).Azimuth>0,"direction");
            for(int i=1;i<1440;i++)
            {
                var a=new Daylight(i-1,"晴",false);var b=new Daylight(i,"晴",false);
                Check(Math.Abs(a.Sun-b.Sun)<.05 && Math.Abs(a.Lamps-b.Lamps)<.05,"time continuity");
            }
        }
    }
}
