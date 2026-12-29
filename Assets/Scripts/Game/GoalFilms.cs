using System;
using System.Linq;
using UnityEngine;

namespace Horizon.Game
{
    [Serializable]
    public sealed class GoalFilm
    {
        public string id, name, idea, first, second, third, reveal, echo, finale, relic;
        public float duration;
        public string asset;
        public string Beat(float progress) => progress < .28f ? first : progress < .72f ? second : third;
        public bool Valid => GoalFilms.Kinds.Contains(id) && duration >= 2 && duration <= 30 &&
            new[] { name,idea,first,second,third,reveal,echo,finale,relic }.All(s => GoalPlanner.Text(s, 70)) &&
            (string.IsNullOrEmpty(asset) || asset.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
    }

    [Serializable]
    public sealed class GoalFilms
    {
        public GoalFilm[] scenes;
        public static readonly string[] Kinds = { "orient","project","choose","learn","practice","verify","create",
            "consult","cooperate","recover","adapt","commit","care","persist",
            "begin","courage","author","control","release","repair","teach","serve","renew","boundary" };
        public static GoalFilms Read(string json)
        {
            var bank = JsonUtility.FromJson<GoalFilms>(json);
            if (bank?.scenes == null || bank.scenes.Length != Kinds.Length ||
                bank.scenes.Any(s => s == null || !s.Valid) ||
                Kinds.Any(id => bank.scenes.Count(s => s.id == id) != 1)) throw new FormatException("Invalid GoalFilms.json");
            return bank;
        }

        public GoalFilm Find(string kind) => scenes.First(s => s.id == kind);
        public static string Match(string text)
        {
            text = (text ?? "").ToLowerInvariant();
            if (Has("修复","补救","更正","道歉","弥补","赔偿","修补")) return "repair";
            if (Has("授权","让对方决定","自主选择","尊重意愿","解除限制","征得同意","无障碍")) return "release";
            if (Has("传授","带教","授课","教会","分享经验","培训新人","写教程","教学")) return "teach";
            if (Has("志愿","公益","社区服务","服务他人","改善用户","捐赠","受益人")) return "serve";
            if (Has("害怕","恐惧","鼓起勇气","上台","面试","答辩","公开演讲","当众")) return "courage";
            if (Has("可控","不可控","备选","风险预案","等待结果","跟踪申请","追踪申请")) return "control";
            if (Has("拒绝","设限","划清界限","保护时间","减少承诺","暂停接单","时间边界")) return "boundary";
            if (Has("标准制定","制定标准","定义标准","价值观","价值排序","确立原则","设定指标","定下标准")) return "author";
            if (Has("第二阶段","新一轮","下一轮","新方向","重启","转型","进阶")) return "renew";
            if (Has("零基础起步","试一次","初次","首次","第一步","第一次","最小版本","先试")) return "begin";
            if (Has("反馈","请教","咨询","访谈","导师","采访","问问")) return "consult";
            if (Has("复盘","重试","纠正","错题","修改","调整","重做","改进")) return "adapt";
            if (Has("核对","验证","核实","检查","评估","验收","试卷","模拟考","复测")) return "verify";
            if (Has("报名","提交","申请","交付","发表","发布","演示","考试")) return "commit";
            if (Has("照护","陪伴","帮助","照顾","倾听","倾诉")) return "care";
            if (Has("合作","协作","共同","一起","沟通","交流","组队","互评")) return "cooperate";
            if (Has("休息","情绪","睡眠","放松","恢复","散步")) return "recover";
            if (Has("坚持","连续","习惯","每日","每天","维持")) return "persist";
            if (Has("选择","决定","比较","权衡","取舍")) return "choose";
            if (Has("计划","排期","规划","安排","目标","预算","路线")) return "project";
            if (Has("现状","起点","盘点","基线","准备","收集")) return "orient";
            if (Has("撰写","创作","设计","制作","实现","建立","搭建","开发","作品")) return "create";
            if (Has("阅读","理解","学习","入门","概念","掌握","研读")) return "learn";
            return "practice";
            bool Has(params string[] words) => words.Any(word => text.Contains(word));
        }
    }
}
