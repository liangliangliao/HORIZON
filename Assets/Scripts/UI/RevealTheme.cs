// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using System.Collections.Generic;
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public enum PracticeSet { Street, Track, Cafe, Desk, Workshop, Bedroom, Shop, Stage, Kitchen, Garden, Library }
    public enum PracticeProp { Map, Shoe, Phone, Book, Folder, Clock, Box, Ticket, Cup, Flower, Record, Coin, Model, Basket, Note }

    public enum RevealMotif { Finish, Pages, Room, Bloom, Workshop, Route, Connection, Savings,
        Rest, Screen, Stage, Table, Writing, Trace, Toast, Dispatch }

    internal readonly struct RevealTheme
    {
        public readonly PracticeSet Set;
        public readonly PracticeProp Prop;
        public readonly RevealMotif Motif;
        private RevealTheme(PracticeSet set,PracticeProp prop,RevealMotif motif)
        { Set=set;Prop=prop;Motif=motif; }
        public Color Accent
        {
            get
            {
                switch(Motif)
                {
                    case RevealMotif.Toast: return new Color(1,.26f,.43f);
                    case RevealMotif.Finish: return new Color(.1f,.86f,1);
                    case RevealMotif.Room: return new Color(.18f,1,.76f);
                    case RevealMotif.Dispatch: return new Color(.27f,.58f,1);
                    default: return new Color(.68f,.43f,1);
                }
            }
        }

        // Stable IDs and physical props from PracticeFilm and PrizeDraw. No
        // text parsing, old action choreography or hidden outcomes are needed.
        private static readonly Dictionary<string,RevealTheme> Sets=new Dictionary<string,RevealTheme>
        {
            ["walk"]=new RevealTheme(PracticeSet.Street,PracticeProp.Map,RevealMotif.Route),
            ["jog"]=new RevealTheme(PracticeSet.Track,PracticeProp.Shoe,RevealMotif.Finish),
            ["explore"]=new RevealTheme(PracticeSet.Street,PracticeProp.Map,RevealMotif.Route),
            ["nightwalk"]=new RevealTheme(PracticeSet.Street,PracticeProp.Shoe,RevealMotif.Route),
            ["opportunity"]=new RevealTheme(PracticeSet.Street,PracticeProp.Folder,RevealMotif.Route),
            ["visit"]=new RevealTheme(PracticeSet.Cafe,PracticeProp.Flower,RevealMotif.Connection),
            ["friend"]=new RevealTheme(PracticeSet.Cafe,PracticeProp.Phone,RevealMotif.Connection),
            ["reconnect"]=new RevealTheme(PracticeSet.Cafe,PracticeProp.Ticket,RevealMotif.Connection),
            ["ask"]=new RevealTheme(PracticeSet.Cafe,PracticeProp.Note,RevealMotif.Connection),
            ["listen"]=new RevealTheme(PracticeSet.Cafe,PracticeProp.Cup,RevealMotif.Connection),
            ["mentor"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["dinner"]=new RevealTheme(PracticeSet.Kitchen,PracticeProp.Cup,RevealMotif.Toast),
            ["together"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Folder,RevealMotif.Workshop),
            ["collaborate"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["teamproject"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Box,RevealMotif.Workshop),
            ["teach"]=new RevealTheme(PracticeSet.Library,PracticeProp.Book,RevealMotif.Pages),
            ["budget"]=new RevealTheme(PracticeSet.Shop,PracticeProp.Coin,RevealMotif.Savings),
            ["comfort"]=new RevealTheme(PracticeSet.Shop,PracticeProp.Cup,RevealMotif.Savings),
            ["impulse"]=new RevealTheme(PracticeSet.Shop,PracticeProp.Basket,RevealMotif.Savings),
            ["overcommit"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Folder,RevealMotif.Writing),
            ["rushjob"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Clock,RevealMotif.Workshop),
            ["commission"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["smalljob"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Box,RevealMotif.Dispatch),
            ["project"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["forge"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["create"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["practice"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["risk"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["resilience"]=new RevealTheme(PracticeSet.Workshop,PracticeProp.Model,RevealMotif.Workshop),
            ["portfolio"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Folder,RevealMotif.Writing),
            ["publish"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Folder,RevealMotif.Writing),
            ["plan"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Note,RevealMotif.Writing),
            ["review"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Folder,RevealMotif.Writing),
            ["study"]=new RevealTheme(PracticeSet.Library,PracticeProp.Book,RevealMotif.Pages),
            ["shortstudy"]=new RevealTheme(PracticeSet.Library,PracticeProp.Clock,RevealMotif.Pages),
            ["library"]=new RevealTheme(PracticeSet.Library,PracticeProp.Book,RevealMotif.Pages),
            ["imagine"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Map,RevealMotif.Writing),
            ["perspective"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Note,RevealMotif.Writing),
            ["commit"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Note,RevealMotif.Writing),
            ["trigger"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Box,RevealMotif.Writing),
            ["avoid"]=new RevealTheme(PracticeSet.Desk,PracticeProp.Folder,RevealMotif.Writing),
            ["rest"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Clock,RevealMotif.Rest),
            ["again"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Note,RevealMotif.Rest),
            ["breathing"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Clock,RevealMotif.Rest),
            ["solo"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Cup,RevealMotif.Rest),
            ["weekend"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Book,RevealMotif.Rest),
            ["scroll"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Phone,RevealMotif.Screen),
            ["episode"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Phone,RevealMotif.Screen),
            ["play"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Phone,RevealMotif.Screen),
            ["music"]=new RevealTheme(PracticeSet.Stage,PracticeProp.Record,RevealMotif.Stage),
            ["concert"]=new RevealTheme(PracticeSet.Stage,PracticeProp.Ticket,RevealMotif.Stage),
            ["celebrate"]=new RevealTheme(PracticeSet.Kitchen,PracticeProp.Cup,RevealMotif.Table),
            ["tidy"]=new RevealTheme(PracticeSet.Bedroom,PracticeProp.Box,RevealMotif.Room),
            ["garden"]=new RevealTheme(PracticeSet.Garden,PracticeProp.Flower,RevealMotif.Bloom),
        };

        public static RevealTheme From(RevealReceipt draw)
        {
            if(draw.Life)
            {
                if(Sets.TryGetValue(draw.Kind,out var set))return set;
                switch(draw.Kind)
                {
                    case "swapdraft":return Sets["collaborate"];
                    case "coverwork":return Sets["smalljob"];
                    case "quietmorning":return Sets["rest"];
                    default:return new RevealTheme(PracticeSet.Desk,PracticeProp.Note,RevealMotif.Trace);
                }
            }
            switch(draw.Kind)
            {
                case "begin":return Sets["walk"];
                case "courage":return Sets["jog"];
                case "author":return Sets["plan"];
                case "control":return Sets["explore"];
                case "release":return Sets["together"];
                case "repair":return Sets["forge"];
                case "teach":return Sets["teach"];
                case "serve":return Sets["garden"];
                case "renew":return Sets["visit"];
                case "boundary":return Sets["tidy"];
                case "orient":return Sets["tidy"];
                case "project":return new RevealTheme(PracticeSet.Desk,PracticeProp.Map,RevealMotif.Route);
                case "choose":return Sets["plan"];
                case "learn":return Sets["study"];
                case "practice":return Sets["practice"];
                case "verify":return Sets["library"];
                case "create":return Sets["forge"];
                case "consult":return Sets["friend"];
                case "cooperate":return Sets["dinner"];
                case "recover":return Sets["breathing"];
                case "adapt":return Sets["review"];
                case "commit":return Sets["smalljob"];
                case "care":return Sets["garden"];
                case "persist":return Sets["jog"];
                default:return Sets["plan"];
            }
        }
    }
}
