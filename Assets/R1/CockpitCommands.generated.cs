// Generated from the shared Figma interaction definitions by Build/unity_export.cjs.
namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        private void ApplyCommand(int command)
        {
            switch (command)
            {
                case 0: Command0(); break;
                case 1: Command1(); break;
                case 2: Command2(); break;
                case 3: Command3(); break;
                case 4: Command4(); break;
                case 5: Command5(); break;
                case 6: Command6(); break;
                case 7: Command7(); break;
                case 8: Command8(); break;
                case 9: Command9(); break;
                case 10: Command10(); break;
                case 11: Command11(); break;
                case 12: Command12(); break;
                case 13: Command13(); break;
                case 14: Command14(); break;
                case 15: Command15(); break;
                case 16: Command16(); break;
                case 17: Command17(); break;
                case 18: Command18(); break;
                case 19: Command19(); break;
                case 20: Command20(); break;
                case 21: Command21(); break;
                case 22: Command22(); break;
                case 23: Command23(); break;
                case 24: Command24(); break;
                case 25: Command25(); break;
                case 26: Command26(); break;
                case 27: Command27(); break;
                case 28: Command28(); break;
                case 29: Command29(); break;
                case 30: Command30(); break;
                case 31: Command31(); break;
                case 32: Command32(); break;
                case 33: Command33(); break;
                case 34: Command34(); break;
                case 35: Command35(); break;
                case 36: Command36(); break;
                case 37: Command37(); break;
                case 38: Command38(); break;
                case 39: Command39(); break;
                case 40: Command40(); break;
                case 41: Command41(); break;
                case 42: Command42(); break;
                case 43: Command43(); break;
                case 44: Command44(); break;
                case 45: Command45(); break;
                case 46: Command46(); break;
                case 47: Command47(); break;
                case 48: Command48(); break;
                case 49: Command49(); break;
                case 50: Command50(); break;
                case 51: Command51(); break;
                case 52: Command52(); break;
                case 53: Command53(); break;
                case 54: Command54(); break;
                case 55: Command55(); break;
                case 56: Command56(); break;
                case 57: Command57(); break;
                case 58: Command58(); break;
                case 59: Command59(); break;
                case 60: Command60(); break;
                case 61: Command61(); break;
                case 62: Command62(); break;
                case 63: Command63(); break;
                case 64: Command64(); break;
                case 65: Command65(); break;
                case 66: Command66(); break;
                case 67: Command67(); break;
                case 68: Command68(); break;
                case 69: Command69(); break;
                case 70: Command70(); break;
                case 71: Command71(); break;
                case 72: Command72(); break;
                case 73: Command73(); break;
                case 74: Command74(); break;
                case 75: Command75(); break;
                case 76: Command76(); break;
                case 77: Command77(); break;
                case 78: Command78(); break;
                case 79: Command79(); break;
                case 80: Command80(); break;
                case 81: Command81(); break;
                case 82: Command82(); break;
                case 83: Command83(); break;
                case 84: Command84(); break;
                case 85: Command85(); break;
                case 86: Command86(); break;
                case 87: Command87(); break;
                case 88: Command88(); break;
                case 89: Command89(); break;
                case 90: Command90(); break;
                case 91: Command91(); break;
                case 92: Command92(); break;
                case 93: Command93(); break;
                case 94: Command94(); break;
                case 95: Command95(); break;
                case 96: Command96(); break;
                case 97: Command97(); break;
                case 98: Command98(); break;
                case 99: Command99(); break;
                case 100: Command100(); break;
                case 101: Command101(); break;
                case 102: Command102(); break;
                case 103: Command103(); break;
                case 104: Command104(); break;
                case 105: Command105(); break;
                case 106: Command106(); break;
                case 107: Command107(); break;
                case 108: Command108(); break;
                case 109: Command109(); break;
                case 110: Command110(); break;
                case 111: Command111(); break;
                case 112: Command112(); break;
                case 113: Command113(); break;
                case 114: Command114(); break;
                case 115: Command115(); break;
                case 116: Command116(); break;
                case 117: Command117(); break;
                case 118: Command118(); break;
                case 119: Command119(); break;
                case 120: Command120(); break;
                case 121: Command121(); break;
                case 122: Command122(); break;
                case 123: Command123(); break;
                case 124: Command124(); break;
                case 125: Command125(); break;
                case 126: Command126(); break;
                case 127: Command127(); break;
                case 128: Command128(); break;
                case 129: Command129(); break;
                case 130: Command130(); break;
                case 131: Command131(); break;
                case 132: Command132(); break;
                case 133: Command133(); break;
                case 134: Command134(); break;
                case 135: Command135(); break;
                case 136: Command136(); break;
                case 137: Command137(); break;
                case 138: Command138(); break;
                case 139: Command139(); break;
                case 140: Command140(); break;
                case 141: Command141(); break;
                case 142: Command142(); break;
                case 143: Command143(); break;
                case 144: Command144(); break;
                case 145: Command145(); break;
                case 146: Command146(); break;
                case 147: Command147(); break;
                case 148: Command148(); break;
                case 149: Command149(); break;
                case 150: Command150(); break;
                case 151: Command151(); break;
                case 152: Command152(); break;
                case 153: Command153(); break;
                case 154: Command154(); break;
                case 155: Command155(); break;
                case 156: Command156(); break;
                case 157: Command157(); break;
                case 158: Command158(); break;
                case 159: Command159(); break;
                case 160: Command160(); break;
                case 161: Command161(); break;
                case 162: Command162(); break;
                case 163: Command163(); break;
                case 164: Command164(); break;
                case 165: Command165(); break;
            }
        }
        private void Command0()
        {
            Scene = "apps";
        }

        private void Command1()
        {
            Scene = "home";
        }

        private void Command2()
        {
            if (Get("gpsLost") == "true")
            {
                Scene = "gps";
            }
            else
            {
                if (Get("guide") == "true")
                {
                    Scene = "navActive";
                }
                else
                {
                    if (Get("arrived") == "true")
                    {
                        Scene = "arrived";
                    }
                    else
                    {
                        Scene = "nav";
                    }
                }
            }
        }

        private void Command3()
        {
            Scene = "vehicle";
        }

        private void Command4()
        {
            if (Get("session") == "Armed")
            {
                Scene = "trackArmed";
            }
            else
            {
                if (Get("session") == "Timing")
                {
                    Scene = "trackLive";
                }
                else
                {
                    if (Get("session") == "Finished")
                    {
                        Scene = "results";
                    }
                    else
                    {
                        Scene = "track";
                    }
                }
            }
        }

        private void Command5()
        {
            Scene = "view";
        }

        private void Command6()
        {
            Scene = "settings";
        }

        private void Command7()
        {
            Scene = "demo";
        }

        private void Command8()
        {
            Scene = "weather";
        }

        private void Command9()
        {
            Scene = "alerts";
        }

        private void Command10()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("engine") == "true")
                {
                    Scene = "stop";
                }
                else
                {
                    Set("engine", "true");
                    Set("rpmIdle", "true");
                    Set("rpm", "900");
                    Set("engineText", "Engine running");
                    Set("ignition", "Stop engine");
                    Scene = "home";
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command11()
        {
            if ((Get("session") == "Armed" || Get("session") == "Timing"))
            {
                if (Get("session") == "Armed")
                {
                    Scene = "trackArmed";
                }
                else
                {
                    if (Get("session") == "Timing")
                    {
                        Scene = "trackLive";
                    }
                    else
                    {
                        if (Get("session") == "Finished")
                        {
                            Scene = "results";
                        }
                        else
                        {
                            Scene = "track";
                        }
                    }
                }
            }
            else
            {
                if ((Get("session") == "Finished" && Get("park") == "true"))
                {
                    Scene = "results";
                }
                else
                {
                    if ((Get("arrived") == "true" && Get("park") == "true"))
                    {
                        Scene = "track";
                    }
                    else
                    {
                        if (Get("gpsLost") == "true")
                        {
                            Scene = "gps";
                        }
                        else
                        {
                            if (Get("guide") == "true")
                            {
                                Scene = "navActive";
                            }
                            else
                            {
                                if (Get("arrived") == "true")
                                {
                                    Scene = "arrived";
                                }
                                else
                                {
                                    Scene = "nav";
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command12()
        {
            Scene = "media";
        }

        private void Command13()
        {
            if (Get("playing") == "true")
            {
                Set("playing", "false");
                Set("playText", "Play");
                Set("mediaStatus", "Paused");
            }
            else
            {
                Set("playing", "true");
                Set("playText", "Pause");
                Set("mediaStatus", "Playing");
            }
        }

        private void Command14()
        {
            if (Get("source") == "FM radio")
            {
                if (Get("song") == "93.9 FM")
                {
                    Set("song", "98.7 FM");
                }
                else
                {
                    if (Get("song") == "98.7 FM")
                    {
                        Set("song", "104.3 FM");
                    }
                    else
                    {
                        Set("song", "93.9 FM");
                    }
                }
            }
            else
            {
                if (Get("song") == "Night Vector")
                {
                    Set("song", "Coastline");
                }
                else
                {
                    if (Get("song") == "Coastline")
                    {
                        Set("song", "Afterglow");
                    }
                    else
                    {
                        Set("song", "Night Vector");
                    }
                }
                if (Get("song") == "Night Vector")
                {
                    Set("artist", "Astra  /  Vol. 01");
                }
                else
                {
                    if (Get("song") == "Coastline")
                    {
                        Set("artist", "Monoform  /  Vol. 02");
                    }
                    else
                    {
                        Set("artist", "Parallel  /  Vol. 03");
                    }
                }
            }
        }

        private void Command15()
        {
            Scene = "climate";
        }

        private void Command16()
        {
            if (Get("cabin") == "16")
            {
                Set("cabin", "16");
            }
            else
            {
                if (Get("cabin") == "17")
                {
                    Set("cabin", "16");
                }
                else
                {
                    if (Get("cabin") == "18")
                    {
                        Set("cabin", "17");
                    }
                    else
                    {
                        if (Get("cabin") == "19")
                        {
                            Set("cabin", "18");
                        }
                        else
                        {
                            if (Get("cabin") == "20")
                            {
                                Set("cabin", "19");
                            }
                            else
                            {
                                if (Get("cabin") == "21")
                                {
                                    Set("cabin", "20");
                                }
                                else
                                {
                                    if (Get("cabin") == "22")
                                    {
                                        Set("cabin", "21");
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "23")
                                        {
                                            Set("cabin", "22");
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "24")
                                            {
                                                Set("cabin", "23");
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "25")
                                                {
                                                    Set("cabin", "24");
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "26")
                                                    {
                                                        Set("cabin", "25");
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "27")
                                                        {
                                                            Set("cabin", "26");
                                                        }
                                                        else
                                                        {
                                                            Set("cabin", "27");
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            if (Get("cabin") == "16")
            {
                if (Get("cabinF") == "true")
                {
                    Set("tempDisplay", "61°F");
                }
                else
                {
                    Set("tempDisplay", "16°C");
                }
            }
            else
            {
                if (Get("cabin") == "17")
                {
                    if (Get("cabinF") == "true")
                    {
                        Set("tempDisplay", "63°F");
                    }
                    else
                    {
                        Set("tempDisplay", "17°C");
                    }
                }
                else
                {
                    if (Get("cabin") == "18")
                    {
                        if (Get("cabinF") == "true")
                        {
                            Set("tempDisplay", "64°F");
                        }
                        else
                        {
                            Set("tempDisplay", "18°C");
                        }
                    }
                    else
                    {
                        if (Get("cabin") == "19")
                        {
                            if (Get("cabinF") == "true")
                            {
                                Set("tempDisplay", "66°F");
                            }
                            else
                            {
                                Set("tempDisplay", "19°C");
                            }
                        }
                        else
                        {
                            if (Get("cabin") == "20")
                            {
                                if (Get("cabinF") == "true")
                                {
                                    Set("tempDisplay", "68°F");
                                }
                                else
                                {
                                    Set("tempDisplay", "20°C");
                                }
                            }
                            else
                            {
                                if (Get("cabin") == "21")
                                {
                                    if (Get("cabinF") == "true")
                                    {
                                        Set("tempDisplay", "70°F");
                                    }
                                    else
                                    {
                                        Set("tempDisplay", "21°C");
                                    }
                                }
                                else
                                {
                                    if (Get("cabin") == "22")
                                    {
                                        if (Get("cabinF") == "true")
                                        {
                                            Set("tempDisplay", "72°F");
                                        }
                                        else
                                        {
                                            Set("tempDisplay", "22°C");
                                        }
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "23")
                                        {
                                            if (Get("cabinF") == "true")
                                            {
                                                Set("tempDisplay", "73°F");
                                            }
                                            else
                                            {
                                                Set("tempDisplay", "23°C");
                                            }
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "24")
                                            {
                                                if (Get("cabinF") == "true")
                                                {
                                                    Set("tempDisplay", "75°F");
                                                }
                                                else
                                                {
                                                    Set("tempDisplay", "24°C");
                                                }
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "25")
                                                {
                                                    if (Get("cabinF") == "true")
                                                    {
                                                        Set("tempDisplay", "77°F");
                                                    }
                                                    else
                                                    {
                                                        Set("tempDisplay", "25°C");
                                                    }
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "26")
                                                    {
                                                        if (Get("cabinF") == "true")
                                                        {
                                                            Set("tempDisplay", "79°F");
                                                        }
                                                        else
                                                        {
                                                            Set("tempDisplay", "26°C");
                                                        }
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "27")
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "81°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "27°C");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "82°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "28°C");
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command17()
        {
            if (Get("cabin") == "16")
            {
                Set("cabin", "17");
            }
            else
            {
                if (Get("cabin") == "17")
                {
                    Set("cabin", "18");
                }
                else
                {
                    if (Get("cabin") == "18")
                    {
                        Set("cabin", "19");
                    }
                    else
                    {
                        if (Get("cabin") == "19")
                        {
                            Set("cabin", "20");
                        }
                        else
                        {
                            if (Get("cabin") == "20")
                            {
                                Set("cabin", "21");
                            }
                            else
                            {
                                if (Get("cabin") == "21")
                                {
                                    Set("cabin", "22");
                                }
                                else
                                {
                                    if (Get("cabin") == "22")
                                    {
                                        Set("cabin", "23");
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "23")
                                        {
                                            Set("cabin", "24");
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "24")
                                            {
                                                Set("cabin", "25");
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "25")
                                                {
                                                    Set("cabin", "26");
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "26")
                                                    {
                                                        Set("cabin", "27");
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "27")
                                                        {
                                                            Set("cabin", "28");
                                                        }
                                                        else
                                                        {
                                                            Set("cabin", "28");
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            if (Get("cabin") == "16")
            {
                if (Get("cabinF") == "true")
                {
                    Set("tempDisplay", "61°F");
                }
                else
                {
                    Set("tempDisplay", "16°C");
                }
            }
            else
            {
                if (Get("cabin") == "17")
                {
                    if (Get("cabinF") == "true")
                    {
                        Set("tempDisplay", "63°F");
                    }
                    else
                    {
                        Set("tempDisplay", "17°C");
                    }
                }
                else
                {
                    if (Get("cabin") == "18")
                    {
                        if (Get("cabinF") == "true")
                        {
                            Set("tempDisplay", "64°F");
                        }
                        else
                        {
                            Set("tempDisplay", "18°C");
                        }
                    }
                    else
                    {
                        if (Get("cabin") == "19")
                        {
                            if (Get("cabinF") == "true")
                            {
                                Set("tempDisplay", "66°F");
                            }
                            else
                            {
                                Set("tempDisplay", "19°C");
                            }
                        }
                        else
                        {
                            if (Get("cabin") == "20")
                            {
                                if (Get("cabinF") == "true")
                                {
                                    Set("tempDisplay", "68°F");
                                }
                                else
                                {
                                    Set("tempDisplay", "20°C");
                                }
                            }
                            else
                            {
                                if (Get("cabin") == "21")
                                {
                                    if (Get("cabinF") == "true")
                                    {
                                        Set("tempDisplay", "70°F");
                                    }
                                    else
                                    {
                                        Set("tempDisplay", "21°C");
                                    }
                                }
                                else
                                {
                                    if (Get("cabin") == "22")
                                    {
                                        if (Get("cabinF") == "true")
                                        {
                                            Set("tempDisplay", "72°F");
                                        }
                                        else
                                        {
                                            Set("tempDisplay", "22°C");
                                        }
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "23")
                                        {
                                            if (Get("cabinF") == "true")
                                            {
                                                Set("tempDisplay", "73°F");
                                            }
                                            else
                                            {
                                                Set("tempDisplay", "23°C");
                                            }
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "24")
                                            {
                                                if (Get("cabinF") == "true")
                                                {
                                                    Set("tempDisplay", "75°F");
                                                }
                                                else
                                                {
                                                    Set("tempDisplay", "24°C");
                                                }
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "25")
                                                {
                                                    if (Get("cabinF") == "true")
                                                    {
                                                        Set("tempDisplay", "77°F");
                                                    }
                                                    else
                                                    {
                                                        Set("tempDisplay", "25°C");
                                                    }
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "26")
                                                    {
                                                        if (Get("cabinF") == "true")
                                                        {
                                                            Set("tempDisplay", "79°F");
                                                        }
                                                        else
                                                        {
                                                            Set("tempDisplay", "26°C");
                                                        }
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "27")
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "81°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "27°C");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "82°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "28°C");
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command18()
        {
            if (Get("defrost") == "true")
            {
                Set("defrost", "false");
                Set("demist", "Off");
                Set("fan", Get("savedFan"));
                Set("automatic", Get("savedMode"));
                Set("vent", Get("savedVent"));
                if (Get("vent") == "Face")
                {
                    Set("faceFlow", "true");
                    Set("feetFlow", "false");
                    Set("glassFlow", "false");
                }
                else
                {
                    if (Get("vent") == "Feet")
                    {
                        Set("faceFlow", "false");
                        Set("feetFlow", "true");
                        Set("glassFlow", "false");
                    }
                    else
                    {
                        Set("faceFlow", "false");
                        Set("feetFlow", "false");
                        Set("glassFlow", "true");
                    }
                }
                Set("ac", Get("savedAC"));
                Set("recirc", Get("savedIntake"));
            }
            else
            {
                Set("savedFan", Get("fan"));
                Set("savedMode", Get("automatic"));
                Set("savedVent", Get("vent"));
                Set("savedAC", Get("ac"));
                Set("savedIntake", Get("recirc"));
                Set("defrost", "true");
                Set("demist", "MAX");
                Set("fan", "5");
                Set("automatic", "Manual");
                Set("vent", "Windshield");
                Set("faceFlow", "false");
                Set("feetFlow", "false");
                Set("glassFlow", "true");
                Set("ac", "On");
                Set("recirc", "Fresh air");
            }
        }

        private void Command19()
        {
            if (Get("hazard") == "true")
            {
                Set("left", "false");
                Set("right", "false");
                Set("hazard", "false");
                Set("signal", "Off");
            }
            else
            {
                Set("left", "true");
                Set("right", "true");
                Set("hazard", "true");
                Set("signal", "Hazards");
            }
        }

        private void Command20()
        {
            Scene = "lamps";
        }

        private void Command21()
        {
            if (Get("defrost") == "false")
            {
                Set("automatic", "Auto");
                Set("fan", "2");
                Set("ac", "On");
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command22()
        {
            if (Get("defrost") == "false")
            {
                Set("automatic", "Manual");
                if (Get("fan") == "0")
                {
                    Set("fan", "0");
                }
                else
                {
                    if (Get("fan") == "1")
                    {
                        Set("fan", "0");
                    }
                    else
                    {
                        if (Get("fan") == "2")
                        {
                            Set("fan", "1");
                        }
                        else
                        {
                            if (Get("fan") == "3")
                            {
                                Set("fan", "2");
                            }
                            else
                            {
                                if (Get("fan") == "4")
                                {
                                    Set("fan", "3");
                                }
                                else
                                {
                                    Set("fan", "4");
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command23()
        {
            if (Get("defrost") == "false")
            {
                Set("vent", "Face");
                Set("faceFlow", "true");
                Set("feetFlow", "false");
                Set("glassFlow", "false");
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command24()
        {
            if (Get("defrost") == "false")
            {
                Set("vent", "Feet");
                Set("faceFlow", "false");
                Set("feetFlow", "true");
                Set("glassFlow", "false");
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command25()
        {
            if (Get("defrost") == "false")
            {
                Set("vent", "Windshield");
                Set("faceFlow", "false");
                Set("feetFlow", "false");
                Set("glassFlow", "true");
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command26()
        {
            if (Get("defrost") == "false")
            {
                Set("automatic", "Manual");
                if (Get("fan") == "0")
                {
                    Set("fan", "1");
                }
                else
                {
                    if (Get("fan") == "1")
                    {
                        Set("fan", "2");
                    }
                    else
                    {
                        if (Get("fan") == "2")
                        {
                            Set("fan", "3");
                        }
                        else
                        {
                            if (Get("fan") == "3")
                            {
                                Set("fan", "4");
                            }
                            else
                            {
                                if (Get("fan") == "4")
                                {
                                    Set("fan", "5");
                                }
                                else
                                {
                                    Set("fan", "5");
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command27()
        {
            if (Get("defrost") == "false")
            {
                if (Get("ac") == "Off")
                {
                    Set("ac", "On");
                }
                else
                {
                    Set("ac", "Off");
                }
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command28()
        {
            if (Get("defrost") == "false")
            {
                if (Get("recirc") == "Fresh air")
                {
                    Set("recirc", "Recirculate");
                }
                else
                {
                    Set("recirc", "Fresh air");
                }
            }
            else
            {
                Scene = "demistInfo";
            }
        }

        private void Command29()
        {
            if (Get("rear") == "Off")
            {
                Set("rear", "On");
            }
            else
            {
                Set("rear", "Off");
            }
        }

        private void Command30()
        {
            if (Get("seatHeat") == "Off")
            {
                Set("seatHeat", "Low");
            }
            else
            {
                if (Get("seatHeat") == "Low")
                {
                    Set("seatHeat", "High");
                }
                else
                {
                    Set("seatHeat", "Off");
                }
            }
        }

        private void Command31()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if ((Get("session") == "Armed" || Get("session") == "Timing"))
                {
                    Scene = "routeBlocked";
                }
                else
                {
                    Set("guide", "true");
                    Set("arrived", "false");
                    Set("nav", "true");
                    Set("gpsLost", "false");
                    Set("routeState", "Guidance active");
                    Set("trip", "APEX Test Circuit");
                    Set("leg", "Harbor Road");
                    Set("nextTurn", "Right in 900 m");
                    Set("dRoute", "2.4 km");
                    Set("mapFollow", "false");
                    Scene = "navActive";
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command32()
        {
            Set("mapFollow", "true");
            Scene = "follow";
        }

        private void Command33()
        {
            Set("driverNav", "true");
            Set("driverView", "Navigate");
            Set("powerView", "false");
            Set("driveView", "false");
            Set("driverNav", "true");
        }

        private void Command34()
        {
            Scene = "endRoute";
        }

        private void Command35()
        {
            Set("mapFollow", "false");
            Scene = "navActive";
        }

        private void Command36()
        {
            if (Get("source") == "FM radio")
            {
                if (Get("song") == "93.9 FM")
                {
                    Set("song", "104.3 FM");
                }
                else
                {
                    if (Get("song") == "98.7 FM")
                    {
                        Set("song", "93.9 FM");
                    }
                    else
                    {
                        Set("song", "98.7 FM");
                    }
                }
            }
            else
            {
                if (Get("song") == "Night Vector")
                {
                    Set("song", "Afterglow");
                }
                else
                {
                    if (Get("song") == "Coastline")
                    {
                        Set("song", "Night Vector");
                    }
                    else
                    {
                        Set("song", "Coastline");
                    }
                }
                if (Get("song") == "Night Vector")
                {
                    Set("artist", "Astra  /  Vol. 01");
                }
                else
                {
                    if (Get("song") == "Coastline")
                    {
                        Set("artist", "Monoform  /  Vol. 02");
                    }
                    else
                    {
                        Set("artist", "Parallel  /  Vol. 03");
                    }
                }
            }
        }

        private void Command37()
        {
            if (Get("volume") == "0%")
            {
                Set("volume", "0%");
            }
            else
            {
                if (Get("volume") == "5%")
                {
                    Set("volume", "0%");
                }
                else
                {
                    if (Get("volume") == "10%")
                    {
                        Set("volume", "5%");
                    }
                    else
                    {
                        if (Get("volume") == "15%")
                        {
                            Set("volume", "10%");
                        }
                        else
                        {
                            if (Get("volume") == "20%")
                            {
                                Set("volume", "15%");
                            }
                            else
                            {
                                if (Get("volume") == "25%")
                                {
                                    Set("volume", "20%");
                                }
                                else
                                {
                                    if (Get("volume") == "30%")
                                    {
                                        Set("volume", "25%");
                                    }
                                    else
                                    {
                                        if (Get("volume") == "35%")
                                        {
                                            Set("volume", "30%");
                                        }
                                        else
                                        {
                                            if (Get("volume") == "40%")
                                            {
                                                Set("volume", "35%");
                                            }
                                            else
                                            {
                                                if (Get("volume") == "45%")
                                                {
                                                    Set("volume", "40%");
                                                }
                                                else
                                                {
                                                    if (Get("volume") == "50%")
                                                    {
                                                        Set("volume", "45%");
                                                    }
                                                    else
                                                    {
                                                        if (Get("volume") == "55%")
                                                        {
                                                            Set("volume", "50%");
                                                        }
                                                        else
                                                        {
                                                            if (Get("volume") == "60%")
                                                            {
                                                                Set("volume", "55%");
                                                            }
                                                            else
                                                            {
                                                                if (Get("volume") == "65%")
                                                                {
                                                                    Set("volume", "60%");
                                                                }
                                                                else
                                                                {
                                                                    if (Get("volume") == "70%")
                                                                    {
                                                                        Set("volume", "65%");
                                                                    }
                                                                    else
                                                                    {
                                                                        if (Get("volume") == "75%")
                                                                        {
                                                                            Set("volume", "70%");
                                                                        }
                                                                        else
                                                                        {
                                                                            if (Get("volume") == "80%")
                                                                            {
                                                                                Set("volume", "75%");
                                                                            }
                                                                            else
                                                                            {
                                                                                if (Get("volume") == "85%")
                                                                                {
                                                                                    Set("volume", "80%");
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (Get("volume") == "90%")
                                                                                    {
                                                                                        Set("volume", "85%");
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        if (Get("volume") == "95%")
                                                                                        {
                                                                                            Set("volume", "90%");
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            Set("volume", "95%");
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command38()
        {
            if (Get("volume") == "0%")
            {
                Set("volume", "5%");
            }
            else
            {
                if (Get("volume") == "5%")
                {
                    Set("volume", "10%");
                }
                else
                {
                    if (Get("volume") == "10%")
                    {
                        Set("volume", "15%");
                    }
                    else
                    {
                        if (Get("volume") == "15%")
                        {
                            Set("volume", "20%");
                        }
                        else
                        {
                            if (Get("volume") == "20%")
                            {
                                Set("volume", "25%");
                            }
                            else
                            {
                                if (Get("volume") == "25%")
                                {
                                    Set("volume", "30%");
                                }
                                else
                                {
                                    if (Get("volume") == "30%")
                                    {
                                        Set("volume", "35%");
                                    }
                                    else
                                    {
                                        if (Get("volume") == "35%")
                                        {
                                            Set("volume", "40%");
                                        }
                                        else
                                        {
                                            if (Get("volume") == "40%")
                                            {
                                                Set("volume", "45%");
                                            }
                                            else
                                            {
                                                if (Get("volume") == "45%")
                                                {
                                                    Set("volume", "50%");
                                                }
                                                else
                                                {
                                                    if (Get("volume") == "50%")
                                                    {
                                                        Set("volume", "55%");
                                                    }
                                                    else
                                                    {
                                                        if (Get("volume") == "55%")
                                                        {
                                                            Set("volume", "60%");
                                                        }
                                                        else
                                                        {
                                                            if (Get("volume") == "60%")
                                                            {
                                                                Set("volume", "65%");
                                                            }
                                                            else
                                                            {
                                                                if (Get("volume") == "65%")
                                                                {
                                                                    Set("volume", "70%");
                                                                }
                                                                else
                                                                {
                                                                    if (Get("volume") == "70%")
                                                                    {
                                                                        Set("volume", "75%");
                                                                    }
                                                                    else
                                                                    {
                                                                        if (Get("volume") == "75%")
                                                                        {
                                                                            Set("volume", "80%");
                                                                        }
                                                                        else
                                                                        {
                                                                            if (Get("volume") == "80%")
                                                                            {
                                                                                Set("volume", "85%");
                                                                            }
                                                                            else
                                                                            {
                                                                                if (Get("volume") == "85%")
                                                                                {
                                                                                    Set("volume", "90%");
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (Get("volume") == "90%")
                                                                                    {
                                                                                        Set("volume", "95%");
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        if (Get("volume") == "95%")
                                                                                        {
                                                                                            Set("volume", "100%");
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            Set("volume", "100%");
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command39()
        {
            Set("source", "Library");
            Set("song", "Night Vector");
            Set("artist", "Astra  /  Vol. 01");
            Scene = "collection";
        }

        private void Command40()
        {
            Set("source", "FM radio");
            Set("song", "93.9 FM");
            Set("artist", "Windsor · FM presets");
            Scene = "radio";
        }

        private void Command41()
        {
            if (Get("valet") == "true")
            {
                Scene = "valetBlock";
            }
            else
            {
                if (Get("phone") == "true")
                {
                    Set("source", "Bluetooth");
                    Set("song", "Night Vector");
                    Set("artist", "R1 demo phone");
                    Scene = "media";
                }
                else
                {
                    if ((Get("park") == "true" && Get("core") == "true"))
                    {
                        Scene = "devices";
                    }
                    else
                    {
                        Scene = "parkOnly";
                    }
                }
            }
        }

        private void Command42()
        {
            Set("song", "Night Vector");
            Set("source", "Library");
            Set("artist", "Astra  /  Vol. 01");
            Set("playing", "true");
            Set("mediaStatus", "Playing");
            Set("playText", "Pause");
            Scene = "media";
        }

        private void Command43()
        {
            Set("song", "Coastline");
            Set("source", "Library");
            Set("artist", "Monoform  /  Vol. 02");
            Set("playing", "true");
            Set("mediaStatus", "Playing");
            Set("playText", "Pause");
            Scene = "media";
        }

        private void Command44()
        {
            Set("song", "Afterglow");
            Set("source", "Library");
            Set("artist", "Parallel  /  Vol. 03");
            Set("playing", "true");
            Set("mediaStatus", "Playing");
            Set("playText", "Pause");
            Scene = "media";
        }

        private void Command45()
        {
            Set("song", "93.9 FM");
            Set("source", "FM radio");
            Set("artist", "Windsor · FM presets");
            Set("playing", "true");
            Set("mediaStatus", "Playing");
            Set("playText", "Pause");
            Scene = "media";
        }

        private void Command46()
        {
            Set("song", "98.7 FM");
            Set("source", "FM radio");
            Set("artist", "Windsor · FM presets");
            Set("playing", "true");
            Set("mediaStatus", "Playing");
            Set("playText", "Pause");
            Scene = "media";
        }

        private void Command47()
        {
            Set("song", "104.3 FM");
            Set("source", "FM radio");
            Set("artist", "Windsor · FM presets");
            Set("playing", "true");
            Set("mediaStatus", "Playing");
            Set("playText", "Pause");
            Scene = "media";
        }

        private void Command48()
        {
            Scene = "oilDetail";
        }

        private void Command49()
        {
            Scene = "coolantDetail";
        }

        private void Command50()
        {
            Scene = "fuelDetail";
        }

        private void Command51()
        {
            Scene = "pressureDetail";
        }

        private void Command52()
        {
            Scene = "preset";
        }

        private void Command53()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "tripReport";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command54()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "assistance";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command55()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("pinMetric", "Oil temperature");
                Set("pinned", Get("oilTemp"));
                Scene = "vehicle";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command56()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("pinMetric", "Coolant temperature");
                Set("pinned", Get("coolant"));
                Scene = "vehicle";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command57()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("pinMetric", "Fuel level");
                Set("pinned", Get("fuel"));
                Scene = "vehicle";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command58()
        {
            Set("driverView", "Drive");
            Set("powerView", "false");
            Set("driveView", "true");
            Set("driverNav", "false");
            Set("driverNav", "false");
        }

        private void Command59()
        {
            Set("driverView", "Navigate");
            Set("powerView", "false");
            Set("driveView", "false");
            Set("driverNav", "true");
            Set("driverNav", "true");
            if (Get("gpsLost") == "true")
            {
                Scene = "gps";
            }
            else
            {
                if (Get("guide") == "true")
                {
                    Scene = "navActive";
                }
                else
                {
                    if (Get("arrived") == "true")
                    {
                        Scene = "arrived";
                    }
                    else
                    {
                        Scene = "nav";
                    }
                }
            }
        }

        private void Command60()
        {
            Set("driverView", "Powertrain");
            Set("powerView", "true");
            Set("driveView", "false");
            Set("driverNav", "false");
            Set("driverNav", "false");
            Scene = "vehicle";
        }

        private void Command61()
        {
            if ((((Get("park") == "true" && Get("core") == "true") && Get("engine") == "true") && (Get("trackMode") == "true" && Get("guide") == "false")))
            {
                Set("session", "Armed");
                Set("lap", "—");
                Set("laps", "0");
                Set("last", "—");
                Set("best", "—");
                Set("delta", "—");
                Set("sessionReport", "No completed laps");
                Set("runningLap", "false");
                Scene = "trackArmed";
            }
            else
            {
                Scene = "trackGate";
            }
        }

        private void Command62()
        {
            Set("session", "Timing");
            Set("runningLap", "true");
            Set("park", "false");
            Set("moving", "true");
            Set("gear", "3");
            Set("gearLabel", "DRIVE");
            Set("speed", "86");
            Set("rpm", "4,800");
            Set("rpmIdle", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "true");
            Set("lap", "00:00.00");
            Scene = "trackLive";
        }

        private void Command63()
        {
            Set("session", "Idle");
            Scene = "track";
        }

        private void Command64()
        {
            if (Get("pause") == "false")
            {
                if (Get("laps") == "0")
                {
                    Set("laps", "1");
                    Set("last", "01:32.48");
                    Set("best", "01:32.48");
                    Set("delta", "—");
                    Set("lap", "00:00.00");
                    Set("sessionReport", "1 completed lap");
                }
                else
                {
                    Set("laps", "2");
                    Set("last", "01:31.26");
                    Set("best", "01:31.26");
                    Set("delta", "−1.22 s");
                    Set("lap", "00:00.00");
                    Set("sessionReport", "2 completed laps");
                }
            }
        }

        private void Command65()
        {
            Scene = "finish";
        }

        private void Command66()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "newSession";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command67()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("trackMode", "false");
                Set("drive", "ROAD");
                Scene = "home";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command68()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("drive", "ROAD");
                Set("trackMode", "false");
                Scene = "vehicle";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command69()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("drive", "TRACK");
                Set("trackMode", "true");
                Scene = "track";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command70()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "screen";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command71()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "audio";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command72()
        {
            if (Get("valet") == "true")
            {
                Scene = "valetBlock";
            }
            else
            {
                if ((Get("park") == "true" && Get("core") == "true"))
                {
                    Scene = "devices";
                }
                else
                {
                    Scene = "parkOnly";
                }
            }
        }

        private void Command73()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "profile";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command74()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "valet";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command75()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "system";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command76()
        {
            if (Get("cabinF") == "false")
            {
                Set("cabinF", "true");
                Set("tempUnit", "°F");
            }
            else
            {
                Set("cabinF", "false");
                Set("tempUnit", "°C");
            }
            if (Get("cabin") == "16")
            {
                if (Get("cabinF") == "true")
                {
                    Set("tempDisplay", "61°F");
                }
                else
                {
                    Set("tempDisplay", "16°C");
                }
            }
            else
            {
                if (Get("cabin") == "17")
                {
                    if (Get("cabinF") == "true")
                    {
                        Set("tempDisplay", "63°F");
                    }
                    else
                    {
                        Set("tempDisplay", "17°C");
                    }
                }
                else
                {
                    if (Get("cabin") == "18")
                    {
                        if (Get("cabinF") == "true")
                        {
                            Set("tempDisplay", "64°F");
                        }
                        else
                        {
                            Set("tempDisplay", "18°C");
                        }
                    }
                    else
                    {
                        if (Get("cabin") == "19")
                        {
                            if (Get("cabinF") == "true")
                            {
                                Set("tempDisplay", "66°F");
                            }
                            else
                            {
                                Set("tempDisplay", "19°C");
                            }
                        }
                        else
                        {
                            if (Get("cabin") == "20")
                            {
                                if (Get("cabinF") == "true")
                                {
                                    Set("tempDisplay", "68°F");
                                }
                                else
                                {
                                    Set("tempDisplay", "20°C");
                                }
                            }
                            else
                            {
                                if (Get("cabin") == "21")
                                {
                                    if (Get("cabinF") == "true")
                                    {
                                        Set("tempDisplay", "70°F");
                                    }
                                    else
                                    {
                                        Set("tempDisplay", "21°C");
                                    }
                                }
                                else
                                {
                                    if (Get("cabin") == "22")
                                    {
                                        if (Get("cabinF") == "true")
                                        {
                                            Set("tempDisplay", "72°F");
                                        }
                                        else
                                        {
                                            Set("tempDisplay", "22°C");
                                        }
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "23")
                                        {
                                            if (Get("cabinF") == "true")
                                            {
                                                Set("tempDisplay", "73°F");
                                            }
                                            else
                                            {
                                                Set("tempDisplay", "23°C");
                                            }
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "24")
                                            {
                                                if (Get("cabinF") == "true")
                                                {
                                                    Set("tempDisplay", "75°F");
                                                }
                                                else
                                                {
                                                    Set("tempDisplay", "24°C");
                                                }
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "25")
                                                {
                                                    if (Get("cabinF") == "true")
                                                    {
                                                        Set("tempDisplay", "77°F");
                                                    }
                                                    else
                                                    {
                                                        Set("tempDisplay", "25°C");
                                                    }
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "26")
                                                    {
                                                        if (Get("cabinF") == "true")
                                                        {
                                                            Set("tempDisplay", "79°F");
                                                        }
                                                        else
                                                        {
                                                            Set("tempDisplay", "26°C");
                                                        }
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "27")
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "81°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "27°C");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "82°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "28°C");
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command77()
        {
            if (Get("distanceUnit") == "Kilometres")
            {
                Set("distanceUnit", "Miles");
                Set("routeDistance", "1.5 mi");
            }
            else
            {
                Set("distanceUnit", "Kilometres");
                Set("routeDistance", "2.4 km");
            }
        }

        private void Command78()
        {
            if (Get("clockMode") == "24 hour")
            {
                Set("clockMode", "12 hour");
                Set("time", "10:24 AM");
            }
            else
            {
                Set("clockMode", "24 hour");
                Set("time", "10:24");
            }
        }

        private void Command79()
        {
            if (Get("bright") == "40%")
            {
                Set("bright", "70%");
            }
            else
            {
                if (Get("bright") == "70%")
                {
                    Set("bright", "100%");
                }
                else
                {
                    Set("bright", "40%");
                }
            }
        }

        private void Command80()
        {
            if (Get("motion") == "Standard")
            {
                Set("motion", "Reduced");
            }
            else
            {
                Set("motion", "Standard");
            }
        }

        private void Command81()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("motion") == "Reduced")
                {
                    Scene = "home";
                }
                else
                {
                    Scene = "startup";
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command82()
        {
            if (Get("bass") == "-3")
            {
                Set("bass", "-3");
            }
            else
            {
                if (Get("bass") == "-2")
                {
                    Set("bass", "-3");
                }
                else
                {
                    if (Get("bass") == "-1")
                    {
                        Set("bass", "-2");
                    }
                    else
                    {
                        if (Get("bass") == "0")
                        {
                            Set("bass", "-1");
                        }
                        else
                        {
                            if (Get("bass") == "1")
                            {
                                Set("bass", "0");
                            }
                            else
                            {
                                if (Get("bass") == "2")
                                {
                                    Set("bass", "1");
                                }
                                else
                                {
                                    Set("bass", "2");
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command83()
        {
            if (Get("bass") == "-3")
            {
                Set("bass", "-2");
            }
            else
            {
                if (Get("bass") == "-2")
                {
                    Set("bass", "-1");
                }
                else
                {
                    if (Get("bass") == "-1")
                    {
                        Set("bass", "0");
                    }
                    else
                    {
                        if (Get("bass") == "0")
                        {
                            Set("bass", "1");
                        }
                        else
                        {
                            if (Get("bass") == "1")
                            {
                                Set("bass", "2");
                            }
                            else
                            {
                                if (Get("bass") == "2")
                                {
                                    Set("bass", "3");
                                }
                                else
                                {
                                    Set("bass", "3");
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command84()
        {
            if (Get("mid") == "-3")
            {
                Set("mid", "-3");
            }
            else
            {
                if (Get("mid") == "-2")
                {
                    Set("mid", "-3");
                }
                else
                {
                    if (Get("mid") == "-1")
                    {
                        Set("mid", "-2");
                    }
                    else
                    {
                        if (Get("mid") == "0")
                        {
                            Set("mid", "-1");
                        }
                        else
                        {
                            if (Get("mid") == "1")
                            {
                                Set("mid", "0");
                            }
                            else
                            {
                                if (Get("mid") == "2")
                                {
                                    Set("mid", "1");
                                }
                                else
                                {
                                    Set("mid", "2");
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command85()
        {
            if (Get("mid") == "-3")
            {
                Set("mid", "-2");
            }
            else
            {
                if (Get("mid") == "-2")
                {
                    Set("mid", "-1");
                }
                else
                {
                    if (Get("mid") == "-1")
                    {
                        Set("mid", "0");
                    }
                    else
                    {
                        if (Get("mid") == "0")
                        {
                            Set("mid", "1");
                        }
                        else
                        {
                            if (Get("mid") == "1")
                            {
                                Set("mid", "2");
                            }
                            else
                            {
                                if (Get("mid") == "2")
                                {
                                    Set("mid", "3");
                                }
                                else
                                {
                                    Set("mid", "3");
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command86()
        {
            if (Get("treble") == "-3")
            {
                Set("treble", "-3");
            }
            else
            {
                if (Get("treble") == "-2")
                {
                    Set("treble", "-3");
                }
                else
                {
                    if (Get("treble") == "-1")
                    {
                        Set("treble", "-2");
                    }
                    else
                    {
                        if (Get("treble") == "0")
                        {
                            Set("treble", "-1");
                        }
                        else
                        {
                            if (Get("treble") == "1")
                            {
                                Set("treble", "0");
                            }
                            else
                            {
                                if (Get("treble") == "2")
                                {
                                    Set("treble", "1");
                                }
                                else
                                {
                                    Set("treble", "2");
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command87()
        {
            if (Get("treble") == "-3")
            {
                Set("treble", "-2");
            }
            else
            {
                if (Get("treble") == "-2")
                {
                    Set("treble", "-1");
                }
                else
                {
                    if (Get("treble") == "-1")
                    {
                        Set("treble", "0");
                    }
                    else
                    {
                        if (Get("treble") == "0")
                        {
                            Set("treble", "1");
                        }
                        else
                        {
                            if (Get("treble") == "1")
                            {
                                Set("treble", "2");
                            }
                            else
                            {
                                if (Get("treble") == "2")
                                {
                                    Set("treble", "3");
                                }
                                else
                                {
                                    Set("treble", "3");
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Command88()
        {
            if (Get("balance") == "Left")
            {
                Set("balance", "Left");
            }
            else
            {
                if (Get("balance") == "Centre")
                {
                    Set("balance", "Left");
                }
                else
                {
                    Set("balance", "Centre");
                }
            }
        }

        private void Command89()
        {
            if (Get("balance") == "Left")
            {
                Set("balance", "Centre");
            }
            else
            {
                if (Get("balance") == "Centre")
                {
                    Set("balance", "Right");
                }
                else
                {
                    Set("balance", "Right");
                }
            }
        }

        private void Command90()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "discover";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command91()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("paired") == "true")
                {
                    Scene = "managePhone";
                }
                else
                {
                    Scene = "discover";
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command92()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("wifi") == "Off")
                {
                    Set("wifi", "On · R1 demo network");
                }
                else
                {
                    Set("wifi", "Off");
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command93()
        {
            Scene = "pairCode";
        }

        private void Command94()
        {
            Scene = "noDevices";
        }

        private void Command95()
        {
            Scene = "devices";
        }

        private void Command96()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("paired", "true");
                Set("phone", "true");
                Set("phoneState", "R1 demo phone · Connected");
                Scene = "devices";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command97()
        {
            Scene = "pairFail";
        }

        private void Command98()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("phone") == "true")
                {
                    Set("phone", "false");
                    Set("phoneState", "R1 demo phone · Saved");
                    if (Get("source") == "Bluetooth")
                    {
                        Set("playing", "false");
                        Set("mediaStatus", "Paused");
                        Set("playText", "Play");
                        Set("source", "Library");
                        Set("song", "Night Vector");
                        Set("artist", "Astra  /  Vol. 01");
                    }
                    Scene = "devices";
                }
                else
                {
                    Set("paired", "true");
                    Set("phone", "true");
                    Set("phoneState", "R1 demo phone · Connected");
                    Scene = "devices";
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command99()
        {
            Scene = "forget";
        }

        private void Command100()
        {
            if (Get("phone") == "true")
            {
                Set("source", "Bluetooth");
                Set("artist", "R1 demo phone");
                Set("song", "Night Vector");
                Scene = "media";
            }
            else
            {
                Scene = "devices";
            }
        }

        private void Command101()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("phone", "false");
                Set("phoneState", "R1 demo phone · Saved");
                if (Get("source") == "Bluetooth")
                {
                    Set("playing", "false");
                    Set("mediaStatus", "Paused");
                    Set("playText", "Play");
                    Set("source", "Library");
                    Set("song", "Night Vector");
                    Set("artist", "Astra  /  Vol. 01");
                }
                Set("paired", "false");
                Set("phoneState", "No device connected");
                Scene = "devices";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command102()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("guest") == "false")
                {
                    Set("ownerCabin", Get("cabin"));
                    Set("ownerMotion", Get("motion"));
                    Set("ownerF", Get("cabinF"));
                    Set("guest", "true");
                    Set("account", "Guest");
                    Set("profileNote", "Guest preferences");
                    Set("cabin", "21");
                    Set("cabinF", "false");
                    Set("tempUnit", "°C");
                    Set("motion", "Reduced");
                }
                if (Get("cabin") == "16")
                {
                    if (Get("cabinF") == "true")
                    {
                        Set("tempDisplay", "61°F");
                    }
                    else
                    {
                        Set("tempDisplay", "16°C");
                    }
                }
                else
                {
                    if (Get("cabin") == "17")
                    {
                        if (Get("cabinF") == "true")
                        {
                            Set("tempDisplay", "63°F");
                        }
                        else
                        {
                            Set("tempDisplay", "17°C");
                        }
                    }
                    else
                    {
                        if (Get("cabin") == "18")
                        {
                            if (Get("cabinF") == "true")
                            {
                                Set("tempDisplay", "64°F");
                            }
                            else
                            {
                                Set("tempDisplay", "18°C");
                            }
                        }
                        else
                        {
                            if (Get("cabin") == "19")
                            {
                                if (Get("cabinF") == "true")
                                {
                                    Set("tempDisplay", "66°F");
                                }
                                else
                                {
                                    Set("tempDisplay", "19°C");
                                }
                            }
                            else
                            {
                                if (Get("cabin") == "20")
                                {
                                    if (Get("cabinF") == "true")
                                    {
                                        Set("tempDisplay", "68°F");
                                    }
                                    else
                                    {
                                        Set("tempDisplay", "20°C");
                                    }
                                }
                                else
                                {
                                    if (Get("cabin") == "21")
                                    {
                                        if (Get("cabinF") == "true")
                                        {
                                            Set("tempDisplay", "70°F");
                                        }
                                        else
                                        {
                                            Set("tempDisplay", "21°C");
                                        }
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "22")
                                        {
                                            if (Get("cabinF") == "true")
                                            {
                                                Set("tempDisplay", "72°F");
                                            }
                                            else
                                            {
                                                Set("tempDisplay", "22°C");
                                            }
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "23")
                                            {
                                                if (Get("cabinF") == "true")
                                                {
                                                    Set("tempDisplay", "73°F");
                                                }
                                                else
                                                {
                                                    Set("tempDisplay", "23°C");
                                                }
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "24")
                                                {
                                                    if (Get("cabinF") == "true")
                                                    {
                                                        Set("tempDisplay", "75°F");
                                                    }
                                                    else
                                                    {
                                                        Set("tempDisplay", "24°C");
                                                    }
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "25")
                                                    {
                                                        if (Get("cabinF") == "true")
                                                        {
                                                            Set("tempDisplay", "77°F");
                                                        }
                                                        else
                                                        {
                                                            Set("tempDisplay", "25°C");
                                                        }
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "26")
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "79°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "26°C");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            if (Get("cabin") == "27")
                                                            {
                                                                if (Get("cabinF") == "true")
                                                                {
                                                                    Set("tempDisplay", "81°F");
                                                                }
                                                                else
                                                                {
                                                                    Set("tempDisplay", "27°C");
                                                                }
                                                            }
                                                            else
                                                            {
                                                                if (Get("cabinF") == "true")
                                                                {
                                                                    Set("tempDisplay", "82°F");
                                                                }
                                                                else
                                                                {
                                                                    Set("tempDisplay", "28°C");
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command103()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("guest") == "true")
                {
                    Set("guest", "false");
                    Set("account", "Robert");
                    Set("profileNote", "Owner preferences");
                    Set("cabin", Get("ownerCabin"));
                    Set("motion", Get("ownerMotion"));
                    Set("cabinF", Get("ownerF"));
                }
                if (Get("cabinF") == "true")
                {
                    Set("tempUnit", "°F");
                }
                else
                {
                    Set("tempUnit", "°C");
                }
                if (Get("cabin") == "16")
                {
                    if (Get("cabinF") == "true")
                    {
                        Set("tempDisplay", "61°F");
                    }
                    else
                    {
                        Set("tempDisplay", "16°C");
                    }
                }
                else
                {
                    if (Get("cabin") == "17")
                    {
                        if (Get("cabinF") == "true")
                        {
                            Set("tempDisplay", "63°F");
                        }
                        else
                        {
                            Set("tempDisplay", "17°C");
                        }
                    }
                    else
                    {
                        if (Get("cabin") == "18")
                        {
                            if (Get("cabinF") == "true")
                            {
                                Set("tempDisplay", "64°F");
                            }
                            else
                            {
                                Set("tempDisplay", "18°C");
                            }
                        }
                        else
                        {
                            if (Get("cabin") == "19")
                            {
                                if (Get("cabinF") == "true")
                                {
                                    Set("tempDisplay", "66°F");
                                }
                                else
                                {
                                    Set("tempDisplay", "19°C");
                                }
                            }
                            else
                            {
                                if (Get("cabin") == "20")
                                {
                                    if (Get("cabinF") == "true")
                                    {
                                        Set("tempDisplay", "68°F");
                                    }
                                    else
                                    {
                                        Set("tempDisplay", "20°C");
                                    }
                                }
                                else
                                {
                                    if (Get("cabin") == "21")
                                    {
                                        if (Get("cabinF") == "true")
                                        {
                                            Set("tempDisplay", "70°F");
                                        }
                                        else
                                        {
                                            Set("tempDisplay", "21°C");
                                        }
                                    }
                                    else
                                    {
                                        if (Get("cabin") == "22")
                                        {
                                            if (Get("cabinF") == "true")
                                            {
                                                Set("tempDisplay", "72°F");
                                            }
                                            else
                                            {
                                                Set("tempDisplay", "22°C");
                                            }
                                        }
                                        else
                                        {
                                            if (Get("cabin") == "23")
                                            {
                                                if (Get("cabinF") == "true")
                                                {
                                                    Set("tempDisplay", "73°F");
                                                }
                                                else
                                                {
                                                    Set("tempDisplay", "23°C");
                                                }
                                            }
                                            else
                                            {
                                                if (Get("cabin") == "24")
                                                {
                                                    if (Get("cabinF") == "true")
                                                    {
                                                        Set("tempDisplay", "75°F");
                                                    }
                                                    else
                                                    {
                                                        Set("tempDisplay", "24°C");
                                                    }
                                                }
                                                else
                                                {
                                                    if (Get("cabin") == "25")
                                                    {
                                                        if (Get("cabinF") == "true")
                                                        {
                                                            Set("tempDisplay", "77°F");
                                                        }
                                                        else
                                                        {
                                                            Set("tempDisplay", "25°C");
                                                        }
                                                    }
                                                    else
                                                    {
                                                        if (Get("cabin") == "26")
                                                        {
                                                            if (Get("cabinF") == "true")
                                                            {
                                                                Set("tempDisplay", "79°F");
                                                            }
                                                            else
                                                            {
                                                                Set("tempDisplay", "26°C");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            if (Get("cabin") == "27")
                                                            {
                                                                if (Get("cabinF") == "true")
                                                                {
                                                                    Set("tempDisplay", "81°F");
                                                                }
                                                                else
                                                                {
                                                                    Set("tempDisplay", "27°C");
                                                                }
                                                            }
                                                            else
                                                            {
                                                                if (Get("cabinF") == "true")
                                                                {
                                                                    Set("tempDisplay", "82°F");
                                                                }
                                                                else
                                                                {
                                                                    Set("tempDisplay", "28°C");
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command104()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("valet", "true");
                Set("valetState", "On");
                Set("profileNote", "Valet privacy active");
                Scene = "home";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command105()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "valetEnd";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command106()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("valet", "false");
                Set("valetState", "Off");
                Set("profileNote", "Owner preferences");
                Scene = "home";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command107()
        {
            Scene = "valet";
        }

        private void Command108()
        {
            if ((Get("caution") == "true" && Get("redFault") == "false"))
            {
                Set("cautionSeen", "true");
                Set("banner", "Oil temperature high  ·  Acknowledged");
            }
            else
            {
                Scene = "warningRules";
            }
        }

        private void Command109()
        {
            Scene = "vehicleBench";
        }

        private void Command110()
        {
            Scene = "roadBench";
        }

        private void Command111()
        {
            Scene = "lighting";
        }

        private void Command112()
        {
            Scene = "faults";
        }

        private void Command113()
        {
            Scene = "trackBench";
        }

        private void Command114()
        {
            Scene = "reset";
        }

        private void Command115()
        {
            Set("left", "true");
            Set("right", "false");
            Set("hazard", "false");
            Set("signal", "Left");
        }

        private void Command116()
        {
            Set("left", "false");
            Set("right", "false");
            Set("hazard", "false");
            Set("signal", "Off");
        }

        private void Command117()
        {
            Set("left", "false");
            Set("right", "true");
            Set("hazard", "false");
            Set("signal", "Right");
        }

        private void Command118()
        {
            Set("left", "true");
            Set("right", "true");
            Set("hazard", "true");
            Set("signal", "Hazards");
        }

        private void Command119()
        {
            if (Get("high") == "true")
            {
                Set("high", "false");
            }
            else
            {
                Set("high", "true");
            }
        }

        private void Command120()
        {
            if (Get("belt") == "true")
            {
                Set("belt", "false");
            }
            else
            {
                Set("belt", "true");
            }
        }

        private void Command121()
        {
            if (Get("parkLamp") == "true")
            {
                Set("parkLamp", "false");
            }
            else
            {
                Set("parkLamp", "true");
            }
        }

        private void Command122()
        {
            Scene = "lampTest";
        }

        private void Command123()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                if (Get("lampTest") == "false")
                {
                    Set("prior_belt", Get("belt"));
                    Set("prior_brake", Get("brake"));
                    Set("prior_abs", Get("abs"));
                    Set("prior_esc", Get("esc"));
                    Set("prior_airbag", Get("airbag"));
                    Set("prior_passenger", Get("passenger"));
                    Set("prior_tpms", Get("tpms"));
                    Set("prior_battery", Get("battery"));
                    Set("prior_oil", Get("oil"));
                    Set("prior_mil", Get("mil"));
                    Set("prior_door", Get("door"));
                    Set("prior_hot", Get("hot"));
                    Set("prior_lowFuel", Get("lowFuel"));
                    Set("prior_parkLamp", Get("parkLamp"));
                    Set("prior_high", Get("high"));
                    Set("prior_left", Get("left"));
                    Set("prior_right", Get("right"));
                    Set("belt", "true");
                    Set("brake", "true");
                    Set("abs", "true");
                    Set("esc", "true");
                    Set("airbag", "true");
                    Set("passenger", "true");
                    Set("tpms", "true");
                    Set("battery", "true");
                    Set("oil", "true");
                    Set("mil", "true");
                    Set("door", "true");
                    Set("hot", "true");
                    Set("lowFuel", "true");
                    Set("parkLamp", "true");
                    Set("high", "true");
                    Set("left", "true");
                    Set("right", "true");
                    Set("lampTest", "true");
                }
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command124()
        {
            if (Get("lampTest") == "true")
            {
                Set("belt", Get("prior_belt"));
                Set("brake", Get("prior_brake"));
                Set("abs", Get("prior_abs"));
                Set("esc", Get("prior_esc"));
                Set("airbag", Get("prior_airbag"));
                Set("passenger", Get("prior_passenger"));
                Set("tpms", Get("prior_tpms"));
                Set("battery", Get("prior_battery"));
                Set("oil", Get("prior_oil"));
                Set("mil", Get("prior_mil"));
                Set("door", Get("prior_door"));
                Set("hot", Get("prior_hot"));
                Set("lowFuel", Get("prior_lowFuel"));
                Set("parkLamp", Get("prior_parkLamp"));
                Set("high", Get("prior_high"));
                Set("left", Get("prior_left"));
                Set("right", Get("prior_right"));
                Set("lampTest", "false");
            }
        }

        private void Command125()
        {
            Set("core", "false");
            Set("coreLost", "true");
            Set("gear", "—");
            Set("speed", "—");
            Set("rpm", "—");
            Set("rpmIdle", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Scene = "startupFailed";
        }

        private void Command126()
        {
            Set("caution", "true");
            Set("cautionSeen", "false");
            Set("alerts", "true");
            Set("oilTemp", "132°C");
            Set("alertTitle", "Oil temperature high");
            Set("alertAdvice", "Reduce engine load. Monitor oil temperature.");
            Set("banner", "Oil temperature high  ·  Reduce engine load");
            if (Get("pinMetric") == "Oil temperature")
            {
                Set("pinned", "132°C");
            }
            if (Get("redFault") == "true")
            {
                Set("redFault", "true");
                Set("oil", "true");
                Set("alerts", "true");
                Set("alertTitle", "Low oil pressure");
                Set("alertAdvice", "Stop safely and switch off the engine.");
                Set("banner", "Low oil pressure  ·  Stop safely");
            }
            Scene = "alerts";
        }

        private void Command127()
        {
            Set("redFault", "true");
            Set("oil", "true");
            Set("alerts", "true");
            Set("alertTitle", "Low oil pressure");
            Set("alertAdvice", "Stop safely and switch off the engine.");
            Set("banner", "Low oil pressure  ·  Stop safely");
            Set("pressure", "Low");
            Scene = "alerts";
        }

        private void Command128()
        {
            Set("oilUnknown", "true");
            Set("oilTemp", "—");
            if (Get("pinMetric") == "Oil temperature")
            {
                Set("pinned", "—");
            }
            Scene = "vehicle";
        }

        private void Command129()
        {
            Set("oilUnknown", "false");
            Set("oilTemp", "125°C");
            if (Get("pinMetric") == "Oil temperature")
            {
                Set("pinned", "125°C");
            }
            Scene = "vehicle";
        }

        private void Command130()
        {
            Set("alerts", "false");
            Set("caution", "false");
            Set("cautionSeen", "false");
            Set("redFault", "false");
            Set("oil", "false");
            Set("oilUnknown", "false");
            Set("oilTemp", "118°C");
            Set("alertTitle", "No active warnings");
            Set("alertAdvice", "Vehicle status is available.");
            Set("banner", "");
            Set("pressure", "325 kPa");
            if (Get("pinMetric") == "Oil temperature")
            {
                Set("pinned", "118°C");
            }
            Scene = "vehicle";
        }

        private void Command131()
        {
            Set("core", "false");
            Set("coreLost", "true");
            Set("gear", "—");
            Set("gearLabel", "UNKNOWN");
            Set("speed", "—");
            Set("rpm", "—");
            Set("rpmIdle", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Scene = "home";
        }

        private void Command132()
        {
            Set("park", "true");
            Set("gear", "P");
            Set("gearLabel", "PARK");
            Set("speed", "0");
            Set("moving", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Set("secondarySpeed", "");
            if (Get("engine") == "true")
            {
                Set("rpm", "900");
                Set("rpmIdle", "true");
            }
            else
            {
                Set("rpm", "0");
                Set("rpmIdle", "false");
            }
            Set("core", "true");
            Set("coreLost", "false");
            Scene = "home";
        }

        private void Command133()
        {
            if (Get("nav") == "true")
            {
                Set("gpsLeg", Get("leg"));
                Set("gpsTurn", Get("nextTurn"));
                Set("gpsDist", Get("dRoute"));
            }
            Set("nav", "false");
            Set("gpsLost", "true");
            Set("nextTurn", "Guidance paused");
            Set("leg", "GPS unavailable");
            Set("dRoute", "—");
            Scene = "gps";
        }

        private void Command134()
        {
            Set("nav", "true");
            Set("gpsLost", "false");
            Set("leg", Get("gpsLeg"));
            Set("nextTurn", Get("gpsTurn"));
            Set("dRoute", Get("gpsDist"));
            if (Get("gpsLost") == "true")
            {
                Scene = "gps";
            }
            else
            {
                if (Get("guide") == "true")
                {
                    Scene = "navActive";
                }
                else
                {
                    if (Get("arrived") == "true")
                    {
                        Scene = "arrived";
                    }
                    else
                    {
                        Scene = "nav";
                    }
                }
            }
        }

        private void Command135()
        {
            Set("engine", "true");
            Set("engineText", "Engine running");
            Set("ignition", "Stop engine");
            Set("park", "false");
            Set("gear", "4");
            Set("gearLabel", "DRIVE");
            Set("speed", "60");
            Set("rpm", "3,200");
            Set("moving", "true");
            Set("rpmIdle", "false");
            Set("rpmRoad", "true");
            Set("rpmTrack", "false");
            Set("drive", "ROAD");
            Set("trackMode", "false");
            Set("guide", "true");
            Set("arrived", "false");
            Set("routeState", "Guidance active");
            Set("trip", "APEX Test Circuit");
            Set("leg", "Ridge Road");
            Set("nextTurn", "Right in 300 m");
            Set("dRoute", "1.8 km");
            Set("mapFollow", "true");
            Set("nav", "true");
            Set("gpsLost", "false");
            Set("driverNav", "true");
            Set("driverView", "Navigate");
            Set("powerView", "false");
            Set("driveView", "false");
            Set("driverNav", "true");
            Set("core", "true");
            Set("coreLost", "false");
            Set("session", "Idle");
            Scene = "navActive";
        }

        private void Command136()
        {
            if (Get("pause") == "false")
            {
                if ((Get("guide") == "true" && (Get("moving") == "true" && Get("nav") == "true")))
                {
                    Set("arrived", "true");
                    Set("guide", "false");
                    Set("routeState", "Arrived");
                    Set("trip", "APEX Test Circuit");
                    Set("leg", "APEX Test Circuit");
                    Set("nextTurn", "Arrived");
                    Set("dRoute", "0 km");
                    Scene = "arrived";
                }
                else
                {
                    Scene = "arrivalGate";
                }
            }
            else
            {
                Scene = "arrivalGate";
            }
        }

        private void Command137()
        {
            Set("park", "true");
            Set("gear", "P");
            Set("gearLabel", "PARK");
            Set("speed", "0");
            Set("moving", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Set("secondarySpeed", "");
            if (Get("engine") == "true")
            {
                Set("rpm", "900");
                Set("rpmIdle", "true");
            }
            else
            {
                Set("rpm", "0");
                Set("rpmIdle", "false");
            }
            if (Get("session") == "Timing")
            {
                Set("runningLap", "false");
                Set("session", "Finished");
            }
            Scene = "home";
        }

        private void Command138()
        {
            Set("weather", "Rain · 12°C");
        }

        private void Command139()
        {
            Set("weather", "Clear · 18°C");
        }

        private void Command140()
        {
            if (Get("pause") == "false")
            {
                Set("pause", "true");
                Set("simulation", "Paused");
            }
            else
            {
                Set("pause", "false");
                Set("simulation", "Live");
            }
        }

        private void Command141()
        {
            if ((Get("core") == "true" && Get("speed") == "0"))
            {
                Set("gear", "P");
                Set("gearLabel", "PARK");
                Set("park", "true");
                Set("moving", "false");
                if (Get("engine") == "false")
                {
                    Set("rpm", "0");
                    Set("rpmIdle", "false");
                }
            }
            else
            {
                Scene = "selectorGate";
            }
        }

        private void Command142()
        {
            if ((Get("core") == "true" && Get("speed") == "0"))
            {
                Set("gear", "R");
                Set("gearLabel", "REVERSE");
                Set("park", "false");
                Set("moving", "false");
                Scene = "reverse";
            }
            else
            {
                Scene = "selectorGate";
            }
        }

        private void Command143()
        {
            if ((Get("core") == "true" && Get("speed") == "0"))
            {
                Set("gear", "N");
                Set("gearLabel", "NEUTRAL");
                Set("park", "false");
                Set("moving", "false");
                if (Get("engine") == "false")
                {
                    Set("rpm", "0");
                    Set("rpmIdle", "false");
                }
            }
            else
            {
                Scene = "selectorGate";
            }
        }

        private void Command144()
        {
            if ((Get("core") == "true" && Get("speed") == "0"))
            {
                Set("gear", "D");
                Set("gearLabel", "DRIVE");
                Set("park", "false");
                Set("moving", "false");
                if (Get("engine") == "false")
                {
                    Set("rpm", "0");
                    Set("rpmIdle", "false");
                }
            }
            else
            {
                Scene = "selectorGate";
            }
        }

        private void Command145()
        {
            if ((Get("core") == "true" && Get("engine") == "true"))
            {
                if (Get("gearLabel") == "DRIVE")
                {
                    if (Get("speed") == "0")
                    {
                        Set("speed", "0");
                    }
                    else
                    {
                        if (Get("speed") == "10")
                        {
                            Set("speed", "0");
                        }
                        else
                        {
                            if (Get("speed") == "20")
                            {
                                Set("speed", "10");
                            }
                            else
                            {
                                if (Get("speed") == "30")
                                {
                                    Set("speed", "20");
                                }
                                else
                                {
                                    if (Get("speed") == "40")
                                    {
                                        Set("speed", "30");
                                    }
                                    else
                                    {
                                        if (Get("speed") == "50")
                                        {
                                            Set("speed", "40");
                                        }
                                        else
                                        {
                                            if (Get("speed") == "60")
                                            {
                                                Set("speed", "50");
                                            }
                                            else
                                            {
                                                if (Get("speed") == "70")
                                                {
                                                    Set("speed", "60");
                                                }
                                                else
                                                {
                                                    if (Get("speed") == "80")
                                                    {
                                                        Set("speed", "70");
                                                    }
                                                    else
                                                    {
                                                        if (Get("speed") == "90")
                                                        {
                                                            Set("speed", "80");
                                                        }
                                                        else
                                                        {
                                                            if (Get("speed") == "100")
                                                            {
                                                                Set("speed", "90");
                                                            }
                                                            else
                                                            {
                                                                if (Get("speed") == "110")
                                                                {
                                                                    Set("speed", "100");
                                                                }
                                                                else
                                                                {
                                                                    if (Get("speed") == "120")
                                                                    {
                                                                        Set("speed", "110");
                                                                    }
                                                                    else
                                                                    {
                                                                        if (Get("speed") == "130")
                                                                        {
                                                                            Set("speed", "120");
                                                                        }
                                                                        else
                                                                        {
                                                                            if (Get("speed") == "140")
                                                                            {
                                                                                Set("speed", "130");
                                                                            }
                                                                            else
                                                                            {
                                                                                if (Get("speed") == "150")
                                                                                {
                                                                                    Set("speed", "140");
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (Get("speed") == "160")
                                                                                    {
                                                                                        Set("speed", "150");
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        if (Get("speed") == "170")
                                                                                        {
                                                                                            Set("speed", "160");
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            if (Get("speed") == "180")
                                                                                            {
                                                                                                Set("speed", "170");
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                if (Get("speed") == "190")
                                                                                                {
                                                                                                    Set("speed", "180");
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    if (Get("speed") == "200")
                                                                                                    {
                                                                                                        Set("speed", "190");
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        if (Get("speed") == "210")
                                                                                                        {
                                                                                                            Set("speed", "200");
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            if (Get("speed") == "220")
                                                                                                            {
                                                                                                                Set("speed", "210");
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                if (Get("speed") == "230")
                                                                                                                {
                                                                                                                    Set("speed", "220");
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    Set("speed", "230");
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    if (Get("speed") == "0")
                    {
                        Set("moving", "false");
                        Set("rpm", "900");
                        Set("rpmIdle", "true");
                        Set("rpmRoad", "false");
                        Set("rpmTrack", "false");
                    }
                    else
                    {
                        Set("moving", "true");
                        Set("park", "false");
                        Set("rpm", "2,200");
                        Set("rpmIdle", "false");
                        Set("rpmRoad", "true");
                        Set("rpmTrack", "false");
                        if ((Get("gearLabel") == "DRIVE" && Get("transmission") == "Automatic"))
                        {
                            Set("gear", "2");
                        }
                    }
                }
                else
                {
                    if (Get("gearLabel") == "REVERSE")
                    {
                        if (Get("speed") == "0")
                        {
                            Set("speed", "0");
                        }
                        else
                        {
                            if (Get("speed") == "1")
                            {
                                Set("speed", "0");
                            }
                            else
                            {
                                if (Get("speed") == "2")
                                {
                                    Set("speed", "1");
                                }
                                else
                                {
                                    if (Get("speed") == "3")
                                    {
                                        Set("speed", "2");
                                    }
                                    else
                                    {
                                        if (Get("speed") == "4")
                                        {
                                            Set("speed", "3");
                                        }
                                        else
                                        {
                                            if (Get("speed") == "5")
                                            {
                                                Set("speed", "4");
                                            }
                                            else
                                            {
                                                if (Get("speed") == "6")
                                                {
                                                    Set("speed", "5");
                                                }
                                                else
                                                {
                                                    if (Get("speed") == "7")
                                                    {
                                                        Set("speed", "6");
                                                    }
                                                    else
                                                    {
                                                        if (Get("speed") == "8")
                                                        {
                                                            Set("speed", "7");
                                                        }
                                                        else
                                                        {
                                                            if (Get("speed") == "9")
                                                            {
                                                                Set("speed", "8");
                                                            }
                                                            else
                                                            {
                                                                Set("speed", "9");
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        if (Get("speed") == "0")
                        {
                            Set("moving", "false");
                            Set("rpm", "900");
                            Set("rpmIdle", "true");
                            Set("rpmRoad", "false");
                            Set("rpmTrack", "false");
                        }
                        else
                        {
                            Set("moving", "true");
                            Set("park", "false");
                            Set("rpm", "2,200");
                            Set("rpmIdle", "false");
                            Set("rpmRoad", "true");
                            Set("rpmTrack", "false");
                            if ((Get("gearLabel") == "DRIVE" && Get("transmission") == "Automatic"))
                            {
                                Set("gear", "2");
                            }
                        }
                    }
                    else
                    {
                        Scene = "speedGate";
                    }
                }
            }
            else
            {
                Scene = "speedGate";
            }
        }

        private void Command146()
        {
            if ((Get("core") == "true" && Get("engine") == "true"))
            {
                if (Get("gearLabel") == "DRIVE")
                {
                    if (Get("speed") == "0")
                    {
                        Set("speed", "10");
                    }
                    else
                    {
                        if (Get("speed") == "10")
                        {
                            Set("speed", "20");
                        }
                        else
                        {
                            if (Get("speed") == "20")
                            {
                                Set("speed", "30");
                            }
                            else
                            {
                                if (Get("speed") == "30")
                                {
                                    Set("speed", "40");
                                }
                                else
                                {
                                    if (Get("speed") == "40")
                                    {
                                        Set("speed", "50");
                                    }
                                    else
                                    {
                                        if (Get("speed") == "50")
                                        {
                                            Set("speed", "60");
                                        }
                                        else
                                        {
                                            if (Get("speed") == "60")
                                            {
                                                Set("speed", "70");
                                            }
                                            else
                                            {
                                                if (Get("speed") == "70")
                                                {
                                                    Set("speed", "80");
                                                }
                                                else
                                                {
                                                    if (Get("speed") == "80")
                                                    {
                                                        Set("speed", "90");
                                                    }
                                                    else
                                                    {
                                                        if (Get("speed") == "90")
                                                        {
                                                            Set("speed", "100");
                                                        }
                                                        else
                                                        {
                                                            if (Get("speed") == "100")
                                                            {
                                                                Set("speed", "110");
                                                            }
                                                            else
                                                            {
                                                                if (Get("speed") == "110")
                                                                {
                                                                    Set("speed", "120");
                                                                }
                                                                else
                                                                {
                                                                    if (Get("speed") == "120")
                                                                    {
                                                                        Set("speed", "130");
                                                                    }
                                                                    else
                                                                    {
                                                                        if (Get("speed") == "130")
                                                                        {
                                                                            Set("speed", "140");
                                                                        }
                                                                        else
                                                                        {
                                                                            if (Get("speed") == "140")
                                                                            {
                                                                                Set("speed", "150");
                                                                            }
                                                                            else
                                                                            {
                                                                                if (Get("speed") == "150")
                                                                                {
                                                                                    Set("speed", "160");
                                                                                }
                                                                                else
                                                                                {
                                                                                    if (Get("speed") == "160")
                                                                                    {
                                                                                        Set("speed", "170");
                                                                                    }
                                                                                    else
                                                                                    {
                                                                                        if (Get("speed") == "170")
                                                                                        {
                                                                                            Set("speed", "180");
                                                                                        }
                                                                                        else
                                                                                        {
                                                                                            if (Get("speed") == "180")
                                                                                            {
                                                                                                Set("speed", "190");
                                                                                            }
                                                                                            else
                                                                                            {
                                                                                                if (Get("speed") == "190")
                                                                                                {
                                                                                                    Set("speed", "200");
                                                                                                }
                                                                                                else
                                                                                                {
                                                                                                    if (Get("speed") == "200")
                                                                                                    {
                                                                                                        Set("speed", "210");
                                                                                                    }
                                                                                                    else
                                                                                                    {
                                                                                                        if (Get("speed") == "210")
                                                                                                        {
                                                                                                            Set("speed", "220");
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            if (Get("speed") == "220")
                                                                                                            {
                                                                                                                Set("speed", "230");
                                                                                                            }
                                                                                                            else
                                                                                                            {
                                                                                                                if (Get("speed") == "230")
                                                                                                                {
                                                                                                                    Set("speed", "240");
                                                                                                                }
                                                                                                                else
                                                                                                                {
                                                                                                                    Set("speed", "240");
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    if (Get("speed") == "0")
                    {
                        Set("moving", "false");
                        Set("rpm", "900");
                        Set("rpmIdle", "true");
                        Set("rpmRoad", "false");
                        Set("rpmTrack", "false");
                    }
                    else
                    {
                        Set("moving", "true");
                        Set("park", "false");
                        Set("rpm", "2,200");
                        Set("rpmIdle", "false");
                        Set("rpmRoad", "true");
                        Set("rpmTrack", "false");
                        if ((Get("gearLabel") == "DRIVE" && Get("transmission") == "Automatic"))
                        {
                            Set("gear", "2");
                        }
                    }
                }
                else
                {
                    if (Get("gearLabel") == "REVERSE")
                    {
                        if (Get("speed") == "0")
                        {
                            Set("speed", "1");
                        }
                        else
                        {
                            if (Get("speed") == "1")
                            {
                                Set("speed", "2");
                            }
                            else
                            {
                                if (Get("speed") == "2")
                                {
                                    Set("speed", "3");
                                }
                                else
                                {
                                    if (Get("speed") == "3")
                                    {
                                        Set("speed", "4");
                                    }
                                    else
                                    {
                                        if (Get("speed") == "4")
                                        {
                                            Set("speed", "5");
                                        }
                                        else
                                        {
                                            if (Get("speed") == "5")
                                            {
                                                Set("speed", "6");
                                            }
                                            else
                                            {
                                                if (Get("speed") == "6")
                                                {
                                                    Set("speed", "7");
                                                }
                                                else
                                                {
                                                    if (Get("speed") == "7")
                                                    {
                                                        Set("speed", "8");
                                                    }
                                                    else
                                                    {
                                                        if (Get("speed") == "8")
                                                        {
                                                            Set("speed", "9");
                                                        }
                                                        else
                                                        {
                                                            if (Get("speed") == "9")
                                                            {
                                                                Set("speed", "10");
                                                            }
                                                            else
                                                            {
                                                                Set("speed", "10");
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        if (Get("speed") == "0")
                        {
                            Set("moving", "false");
                            Set("rpm", "900");
                            Set("rpmIdle", "true");
                            Set("rpmRoad", "false");
                            Set("rpmTrack", "false");
                        }
                        else
                        {
                            Set("moving", "true");
                            Set("park", "false");
                            Set("rpm", "2,200");
                            Set("rpmIdle", "false");
                            Set("rpmRoad", "true");
                            Set("rpmTrack", "false");
                            if ((Get("gearLabel") == "DRIVE" && Get("transmission") == "Automatic"))
                            {
                                Set("gear", "2");
                            }
                        }
                    }
                    else
                    {
                        Scene = "speedGate";
                    }
                }
            }
            else
            {
                Scene = "speedGate";
            }
        }

        private void Command147()
        {
            Set("transmission", "Automatic");
        }

        private void Command148()
        {
            if ((Get("gearLabel") == "DRIVE" && Get("moving") == "true"))
            {
                Set("transmission", "Manual");
                if (Get("gear") == "1")
                {
                    Set("gear", "2");
                }
                else
                {
                    if (Get("gear") == "2")
                    {
                        Set("gear", "3");
                    }
                    else
                    {
                        if (Get("gear") == "3")
                        {
                            Set("gear", "4");
                        }
                        else
                        {
                            if (Get("gear") == "4")
                            {
                                Set("gear", "5");
                            }
                            else
                            {
                                if (Get("gear") == "5")
                                {
                                    Set("gear", "6");
                                }
                                else
                                {
                                    if (Get("gear") == "6")
                                    {
                                        Set("gear", "7");
                                    }
                                    else
                                    {
                                        if (Get("gear") == "7")
                                        {
                                            Set("gear", "8");
                                        }
                                        else
                                        {
                                            Set("gear", "8");
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                Scene = "speedGate";
            }
        }

        private void Command149()
        {
            Set("park", "true");
            Set("gear", "P");
            Set("gearLabel", "PARK");
            Set("speed", "0");
            Set("moving", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Set("secondarySpeed", "");
            if (Get("engine") == "true")
            {
                Set("rpm", "900");
                Set("rpmIdle", "true");
            }
            else
            {
                Set("rpm", "0");
                Set("rpmIdle", "false");
            }
            Set("guide", "false");
            Set("arrived", "false");
            Set("routeState", "No active route");
            Set("trip", "No active route");
            Set("leg", "APEX Test Grounds");
            Set("nextTurn", "Plan on companion");
            Set("dRoute", "—");
            Set("mapFollow", "false");
            Set("driverNav", "false");
            Set("driverView", "Drive");
            Set("powerView", "false");
            Set("driveView", "true");
            Set("driverNav", "false");
            Set("engine", "true");
            Set("engineText", "Engine running");
            Set("ignition", "Stop engine");
            Set("rpmIdle", "true");
            Set("rpm", "900");
            Set("drive", "TRACK");
            Set("trackMode", "true");
            Set("session", "Idle");
            Set("core", "true");
            Set("coreLost", "false");
            Scene = "track";
        }

        private void Command150()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("park", "true");
                Set("gear", "P");
                Set("gearLabel", "PARK");
                Set("speed", "0");
                Set("moving", "false");
                Set("rpmRoad", "false");
                Set("rpmTrack", "false");
                Set("secondarySpeed", "");
                Set("engine", "false");
                Set("engineText", "Engine off");
                Set("rpm", "0");
                Set("rpmIdle", "false");
                Set("ignition", "Start engine");
                Scene = "home";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command151()
        {
            Set("guide", "false");
            Set("arrived", "false");
            Set("routeState", "No active route");
            Set("trip", "No active route");
            Set("leg", "APEX Test Grounds");
            Set("nextTurn", "Plan on companion");
            Set("dRoute", "—");
            Set("mapFollow", "false");
            Scene = "nav";
        }

        private void Command152()
        {
            Set("session", "Finished");
            Set("runningLap", "false");
            Scene = "results";
        }

        private void Command153()
        {
            Scene = "results";
        }

        private void Command154()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Set("session", "Idle");
                Set("laps", "0");
                Set("lap", "—");
                Set("best", "—");
                Set("delta", "—");
                Set("last", "—");
                Set("sessionReport", "No completed laps");
                Scene = "track";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command155()
        {
            Set("engine", "false");
            Set("engineText", "Engine off");
            Set("ignition", "Start engine");
            Set("drive", "ROAD");
            Set("trackMode", "false");
            Set("park", "true");
            Set("gear", "P");
            Set("gearLabel", "PARK");
            Set("speed", "0");
            Set("rpm", "0");
            Set("moving", "false");
            Set("rpmIdle", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Set("odo", "12,480 km");
            Set("core", "true");
            Set("coreLost", "false");
            Set("nav", "true");
            Set("guide", "false");
            Set("arrived", "false");
            Set("routeState", "No active route");
            Set("leg", "APEX Test Grounds");
            Set("nextTurn", "Plan on companion");
            Set("driverView", "Drive");
            Set("powerView", "false");
            Set("driveView", "true");
            Set("driverNav", "false");
            Set("trip", "No active route");
            Set("dRoute", "—");
            Set("driverNav", "false");
            Set("mapFollow", "false");
            Set("gpsLost", "false");
            Set("cabin", "21");
            Set("fan", "2");
            Set("automatic", "Manual");
            Set("vent", "Face");
            Set("faceFlow", "true");
            Set("feetFlow", "false");
            Set("glassFlow", "false");
            Set("ac", "Off");
            Set("recirc", "Fresh air");
            Set("demist", "Off");
            Set("defrost", "false");
            Set("rear", "Off");
            Set("seatHeat", "Off");
            Set("savedFan", "2");
            Set("savedMode", "Manual");
            Set("savedVent", "Face");
            Set("savedAC", "Off");
            Set("savedIntake", "Fresh air");
            Set("playing", "false");
            Set("playText", "Play");
            Set("mediaStatus", "Paused");
            Set("source", "Library");
            Set("song", "Night Vector");
            Set("artist", "Astra  /  Vol. 01");
            Set("volume", "50%");
            Set("phone", "false");
            Set("phoneState", "No device connected");
            Set("paired", "false");
            Set("wifi", "Off");
            Set("account", "Robert");
            Set("guest", "false");
            Set("motion", "Standard");
            Set("tempUnit", "°C");
            Set("distanceUnit", "Kilometres");
            Set("clockMode", "24 hour");
            Set("time", "10:24");
            Set("weather", "Clear · 18°C");
            Set("seatPref", "Off");
            Set("bright", "70%");
            Set("balance", "Centre");
            Set("bass", "0");
            Set("mid", "0");
            Set("treble", "0");
            Set("valet", "false");
            Set("valetState", "Off");
            Set("caution", "false");
            Set("cautionSeen", "false");
            Set("redFault", "false");
            Set("alerts", "false");
            Set("oilUnknown", "false");
            Set("oilTemp", "92°C");
            Set("coolant", "88°C");
            Set("fuel", "65%");
            Set("pressure", "325 kPa");
            Set("pinMetric", "Oil temperature");
            Set("pinned", "92°C");
            Set("signal", "Off");
            Set("left", "false");
            Set("right", "false");
            Set("high", "false");
            Set("hazard", "false");
            Set("belt", "false");
            Set("brake", "false");
            Set("abs", "false");
            Set("esc", "false");
            Set("airbag", "false");
            Set("passenger", "false");
            Set("tpms", "false");
            Set("battery", "false");
            Set("oil", "false");
            Set("mil", "false");
            Set("door", "false");
            Set("hot", "false");
            Set("lowFuel", "false");
            Set("parkLamp", "false");
            Set("session", "Idle");
            Set("lap", "—");
            Set("best", "—");
            Set("last", "—");
            Set("delta", "—");
            Set("laps", "0");
            Set("runningLap", "false");
            Set("pause", "false");
            Set("simulation", "Live");
            Set("sessionReport", "No completed laps");
            Set("alertTitle", "No active warnings");
            Set("alertAdvice", "Vehicle status is available.");
            Set("banner", "");
            Set("tempDisplay", "21°C");
            Set("fuelLabel", "Tank level");
            Set("routeDistance", "2.4 km");
            Set("feedback", "");
            Set("heatLost", "false");
            Set("secondarySpeed", "");
            Set("profileNote", "Owner preferences");
            Set("cooled", "false");
            Set("cabinF", "false");
            Set("ownerCabin", "21");
            Set("ownerMotion", "Standard");
            Set("ownerF", "false");
            Set("lampTest", "false");
            Set("transmission", "Automatic");
            Set("powerView", "false");
            Set("driveView", "true");
            Set("tripDistance", "0.0 km");
            Set("lampPulse", "false");
            Set("faceFlow", "true");
            Set("feetFlow", "false");
            Set("glassFlow", "false");
            Set("homeAction", "Plan route");
            Set("showRoute", "false");
            Set("showRoad", "false");
            Set("helpState", "Standby");
            Set("score", "—");
            Set("driveSummary", "No completed drive");
            Set("hasTrip", "false");
            Set("previewGear", "Automatic");
            Set("dayTime", "02 NOV · MONDAY");
            Set("gpsLeg", "APEX Test Grounds");
            Set("gpsTurn", "Plan on companion");
            Set("gpsDist", "—");
            Set("satelliteLocation", "0");
            Set("dark", "false");
            Set("valetPhone", "");
            Set("service", "No service warnings");
            Set("prior_belt", "false");
            Set("prior_brake", "false");
            Set("prior_abs", "false");
            Set("prior_esc", "false");
            Set("prior_airbag", "false");
            Set("prior_passenger", "false");
            Set("prior_tpms", "false");
            Set("prior_battery", "false");
            Set("prior_oil", "false");
            Set("prior_mil", "false");
            Set("prior_door", "false");
            Set("prior_hot", "false");
            Set("prior_lowFuel", "false");
            Set("prior_parkLamp", "false");
            Set("prior_high", "false");
            Set("prior_left", "false");
            Set("prior_right", "false");
            Scene = "home";
        }

        private void Command156()
        {
            Scene = "track";
        }

        private void Command157()
        {
            Set("left", "true");
            Set("right", "true");
            Set("hazard", "true");
            Set("signal", "Hazards");
            Set("helpState", "Hazards active");
            Scene = "assistanceOn";
        }

        private void Command158()
        {
            Set("left", "false");
            Set("right", "false");
            Set("hazard", "false");
            Set("signal", "Off");
            Set("helpState", "Standby");
            Scene = "vehicle";
        }

        private void Command159()
        {
            Set("core", "true");
            Set("coreLost", "false");
            Set("park", "true");
            Set("gear", "P");
            Set("gearLabel", "PARK");
            Set("speed", "0");
            Set("moving", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Set("secondarySpeed", "");
            if (Get("engine") == "true")
            {
                Set("rpm", "900");
                Set("rpmIdle", "true");
            }
            else
            {
                Set("rpm", "0");
                Set("rpmIdle", "false");
            }
            Scene = "home";
        }

        private void Command160()
        {
            if (Get("valet") == "true")
            {
                Scene = "valetBlock";
            }
            else
            {
                Scene = "phone";
            }
        }

        private void Command161()
        {
            if (Get("phone") == "true")
            {
                Set("wasPlaying", Get("playing"));
                Set("playing", "false");
                Set("mediaStatus", "Call audio");
                Set("playText", "Play");
                Set("call", "Circuit desk");
                Set("callActive", "true");
                Scene = "call";
            }
            else
            {
                if ((Get("park") == "true" && Get("core") == "true"))
                {
                    Scene = "devices";
                }
                else
                {
                    Scene = "parkOnly";
                }
            }
        }

        private void Command162()
        {
            if ((Get("park") == "true" && Get("core") == "true"))
            {
                Scene = "devices";
            }
            else
            {
                Scene = "parkOnly";
            }
        }

        private void Command163()
        {
            Set("callActive", "false");
            Set("call", "Idle");
            Set("playing", Get("wasPlaying"));
            if (Get("wasPlaying") == "true")
            {
                Set("playText", "Pause");
                Set("mediaStatus", "Playing");
            }
            else
            {
                Set("playText", "Play");
                Set("mediaStatus", "Paused");
            }
            Scene = "phone";
        }

        private void Command164()
        {
            Set("park", "true");
            Set("gear", "P");
            Set("gearLabel", "PARK");
            Set("speed", "0");
            Set("moving", "false");
            Set("rpmRoad", "false");
            Set("rpmTrack", "false");
            Set("secondarySpeed", "");
            if (Get("engine") == "true")
            {
                Set("rpm", "900");
                Set("rpmIdle", "true");
            }
            else
            {
                Set("rpm", "0");
                Set("rpmIdle", "false");
            }
            Scene = "home";
        }

        private void Command165()
        {
            if (Get("cameraOK") == "true")
            {
                Set("cameraOK", "false");
                Set("cameraLost", "true");
            }
            else
            {
                Set("cameraOK", "true");
                Set("cameraLost", "false");
            }
        }
    }
}
