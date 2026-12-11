#!/usr/bin/env python3
"""
Storylines T, U (realms 9-10), V, W (merit / karma) and X (mending a marriage), 6.6.2: the dialogue of every step.
python scripts/content/storylines-late.py (from the repository root; `pip install opencc`) writes:
- the texts story_<key> into 3161035078/ModProject/ModConf/story_localText.json (en / ch / tc from ch by OpenCC / kr;
  ids of existing keys kept, new keys the next free ids, keys of these lines no longer listed removed, also from the 8
  locale files), then translate the new ones: GuiGuBaHuang-ModLib/Translate/ai_bridge.py;
- the quests of the lines (story_taskBase.json, ids StoryEvent.TaskId: LINE_TASK_ID + 1 + the index of the line);
- docs/Taoist/Storylines/T-Heavenly-Ledger.md, U-First-Blood.md, V-Weighing-Bell.md, W-Debt-Collector.md,
  X-Mending-Bond.md (the dialogue, generated: edit this script, not the pages).
Tokens: {p} the player, {V} {E} {K} {M} {X} {C} {A} {P} the roles of a line, {0}.. arguments given by the code.
A line "{X}: \"...\"" is said by the role X (its portrait); narration has no "Name:" before a quote.
"""

LINES = {
    "T": ("T-Heavenly-Ledger.md", "The Heavenly Ledger", "opens at realm 9 (Reborn); `{V}` Registrar Wen, a celestial clerk"),
    "U": ("U-First-Blood.md", "The First Blood", "opens at realm 10 (Transcendent); `{E}` the rival elder, `{K}` the young one"),
    "V": ("V-Weighing-Bell.md", "The Weighing Bell", "merit level 3+ (Blessed Virtue); `{M}` the bell monk, `{X}` the merit seller"),
    "W": ("W-Debt-Collector.md", "The Debt Collector", "karma level -2 or lower (Wicked); `{C}` the collector, `{A}` the avenger"),
    "X": ("X-Mending-Bond.md", "Mending the Bond", "opened by a broken marriage (FamilyEvent, the rift of longing); `{P}` the companion who left"),
}

# key -> (en, ch, kr). Order = the order of the pages.
T = {}
def t(key, en, ch, kr):
    T[key] = (en, ch, kr)

# ================================================================ T The Heavenly Ledger
t("name_T", "The Heavenly Ledger", "天书", "천서")
t("task_T0", "A golden scroll fell from the sky. Hear out {V}, the clerk of the Heavenly Register.", "一卷金书从天而降。听天册书吏{V}把话说完。", "하늘에서 금빛 두루마리가 떨어졌다. 천책의 서리 {V}의 말을 들어라.")
t("task_T1", "The audit: answer for three entries of your life (within 2 years).", "清算：为你一生中的三条记录作答（两年内）。", "감사: 당신 삶의 세 항목에 답하라 (2년 안).")
t("task_T2", "The witnesses come up the cloud stairs.", "证人们登上云梯。", "증인들이 구름 계단을 오른다.")
t("task_T3", "A page of your ledger was stolen: get it back (within 3 years).", "你天书中的一页被偷了：把它夺回来（三年内）。", "당신 천서의 한 장을 도둑맞았다: 되찾아라 (3년 안).")
t("task_T4", "The verdict waits for your breakthrough to the tenth realm.", "裁决等待你突破至第十境界。", "판결은 당신이 제10경지로 돌파하기를 기다린다.")
t("T0_1", "A golden scroll falls out of a clear sky and hits you on the head.", "一卷金书从晴空中掉下来，正好砸在你头上。", "맑은 하늘에서 금빛 두루마리가 떨어져 당신의 머리를 때린다.")
t("T0_2", "A tired man in grey robes climbs down a cloud after it, an abacus under his arm.\n{V}: \"Cultivator {p}? Good. Your name has come up for the Register of Immortals. Congratulations. Unfortunately...\"\nHe unrolls the scroll. It keeps unrolling.\n{V}: \"...your file is thick.\"",
  "一个穿灰袍、满脸倦容的男人夹着算盘，顺着云追下来。\n{V}：“修士{p}？很好。你的名字被提上了仙籍名册。恭喜。只可惜……”\n他展开书卷。书卷越展越长。\n{V}：“……你的卷宗很厚。”",
  "회색 도포를 입은 지친 사내가 주판을 끼고 구름을 타고 내려온다.\n{V}: \"수사 {p}? 좋군. 당신 이름이 선적 명부에 올랐소. 축하하오. 다만...\"\n그가 두루마리를 편다. 끝없이 펴진다.\n{V}: \"...당신 서류가 두껍소.\"")
t("T0_2_o1", "\"How thick?\"", "“有多厚？”", "\"얼마나 두꺼운데?\"")
t("T0_2_o2", "\"I don't need Heaven's permission.\"", "“我不需要天的许可。”", "\"하늘의 허락 따위 필요 없다.\"")
t("T0_3a", "{V}: \"Thick enough that I brought lunch.\"", "{V}：“厚到我带了午饭来。”", "{V}: \"점심을 싸 올 만큼 두껍소.\"")
t("T0_3b", "{V}: \"Nobody does. Until the lightning. Sign here, please - that was a joke. Don't sign anything yet.\"", "{V}：“谁都不需要。直到雷劫落下来。请在这里签字——开玩笑的。先什么都别签。”", "{V}: \"다들 필요 없지. 벼락이 떨어지기 전까진. 여기 서명하시오 - 농담이오. 아직 아무것도 서명하지 마시오.\"")
t("T0_race_human", "{V}: \"Human. Good, we have a form for that.\"", "{V}：“人族。很好，这个有现成的表格。”", "{V}: \"인족. 좋소, 그건 양식이 있소.\"")
t("T0_race_demon", "{V}: \"Demon beast... form B-7, in triplicate. And please don't eat the clerk. The last one is still on leave.\"", "{V}：“妖族……乙七号表，一式三份。还有，请别吃书吏。上一个到现在还在休假。”", "{V}: \"요족... 을칠호 양식, 세 부. 그리고 서리를 잡아먹지 마시오. 지난번 서리는 아직 휴가 중이오.\"")
t("T0_race_devil", "{V}: \"Your file is red. Not the ink - the file. We will come back to that.\"", "{V}：“你的卷宗是红的。不是墨——是卷宗本身。这个回头再说。”", "{V}: \"당신 서류는 빨갛소. 먹이 아니라 - 서류가. 그건 나중에 다시 얘기하지.\"")
t("T0_race_spirit", "{V}: \"Spirit. Filed under weather, for historical reasons. Don't ask.\"", "{V}：“灵族。因为历史原因，归在天气类里。别问。”", "{V}: \"영족. 역사적 이유로 날씨 항목에 분류되오. 묻지 마시오.\"")
t("T0_race_dragon", "{V}: \"Dragons have their own register. Older. Ruder. They sent you back to us.\"", "{V}：“龙族有自己的名册。更古老，也更无礼。他们把你退回给我们了。”", "{V}: \"용족은 자기들 명부가 따로 있소. 더 오래되고, 더 무례하지. 그쪽에서 당신을 우리한테 돌려보냈소.\"")
t("T0_race_ghost", "{V}: \"Technically you are already dead, which complicates the paperwork considerably.\"", "{V}：“严格来说你已经死了，这让手续复杂了不少。”", "{V}: \"엄밀히 말해 당신은 이미 죽은 몸이라, 서류가 꽤 복잡해지오.\"")
t("T0_4", "{V}: \"First, the audit. I will come back when you are ready. Heaven is patient. I am not, but Heaven is.\"", "{V}：“先清算。等你准备好了我再来。天很有耐心。我没有，但天有。”", "{V}: \"우선 감사부터. 준비되면 다시 오겠소. 하늘은 인내심이 있소. 나는 없지만, 하늘은 있소.\"")
t("T1_1", "{V} sits down on a cloud as if it were a chair. The abacus clicks.\n{V}: \"Three entries glow brighter than the rest. One at a time.\"", "{V}把云当椅子坐下，算盘噼啪作响。\n{V}：“有三条记录比其他的更亮。一条一条来。”", "{V}이(가) 구름을 의자 삼아 앉는다. 주판알이 딸깍인다.\n{V}: \"세 항목이 유난히 빛나는군. 하나씩 합시다.\"")
t("T1_e", "{V}: \"Entry: {0}. Explanation?\"", "{V}：“记录：{0}。解释？”", "{V}: \"항목: {0}. 해명하시오.\"")
t("T1_e_o1", "\"I'd do it again.\"", "“再来一次我还会这么做。”", "\"다시 해도 그렇게 할 거다.\"")
t("T1_e_o2", "\"I was wrong.\"", "“是我错了。”", "\"내가 틀렸다.\"")
t("T1_e_o3", "\"Here is a donation.\" ({1} spirit stones)", "“这是一点捐献。”（{1}灵石）", "\"여기 기부금이오.\" (영석 {1})")
t("T1_entry_line", "how \"{0}\" ended", "《{0}》的结局", "「{0}」의 결말")
t("T1_entry_merit", "your deeds - {0}", "你的所作所为——{0}", "당신의 행적 - {0}")
t("T1_entry_purse", "a purse of {0} spirit stones", "一个装着{0}灵石的钱袋", "영석 {0}이 든 주머니")
t("T1_entry_blood", "the blood of other races on your hands", "你手上其他种族的血", "당신 손에 묻은 다른 종족의 피")
t("T1_stand", "{V}: \"Noted. Firmly.\"", "{V}：“记下了。很坚决。”", "{V}: \"기록했소. 단호하게.\"")
t("T1_remorse", "{V} writes something small in the margin.\n{V}: \"Remorse. It counts. Half.\"", "{V}在页边写了一行小字。\n{V}：“悔意。算数。算一半。”", "{V}이(가) 여백에 작게 뭔가를 적는다.\n{V}: \"뉘우침. 인정되오. 절반만.\"")
t("T1_donate", "{V}: \"Heaven does not take bribes. Heaven takes donations. There is a difference. The difference is the receipt.\"", "{V}：“天不收贿赂。天收捐献。两者有区别。区别在于收据。”", "{V}: \"하늘은 뇌물을 받지 않소. 하늘은 기부를 받지. 차이가 있소. 차이는 영수증이오.\"")
t("T1_bribe", "{V}: \"Twice was a donation. Three times is a bribe. Put it away.\"", "{V}：“两次是捐献。三次就是贿赂了。收起来。”", "{V}: \"두 번은 기부. 세 번이면 뇌물이오. 넣어 두시오.\"")
t("T1_end", "{V} snaps the abacus shut.\n{V}: \"Balance: {0}. Not the worst I have seen. Not the best. The witnesses will decide the rest.\"", "{V}啪地合上算盘。\n{V}：“结余：{0}。不是我见过最差的，也不是最好的。剩下的交给证人。”", "{V}이(가) 주판을 탁 닫는다.\n{V}: \"잔액: {0}. 내가 본 최악은 아니오. 최선도 아니고. 나머지는 증인들이 정할 거요.\"")
t("T1_bal_good", "in your favour", "对你有利", "당신에게 유리함")
t("T1_bal_even", "even", "持平", "균형")
t("T1_bal_bad", "against you", "对你不利", "당신에게 불리함")
t("T1_late", "{V}: \"You missed your audit. The Register audited you anyway. In your absence. Very thoroughly.\"", "{V}：“你错过了清算。名册照样清算了你。在你缺席的情况下。非常彻底。”", "{V}: \"감사를 놓쳤군. 명부가 어쨌든 감사했소. 당신 없이. 아주 철저하게.\"")
t("T2_1", "Footsteps come up the cloud stairs, one by one: the people of your life.", "脚步声一个接一个登上云梯：是你这一生遇见的人。", "구름 계단을 오르는 발소리가 하나씩 들린다: 당신 삶의 사람들이다.")
t("T2_good", "{0} comes up the stairs and stands beside you.\n\"For {p}. Because of \"{1}\". You know why.\"", "{0}登上云梯，站到你身旁。\n“我为{p}作证。因为《{1}》。你知道为什么。”", "{0}이(가) 계단을 올라 당신 곁에 선다.\n\"{p}을(를) 위해 왔소. 「{1}」 때문에. 이유는 당신이 알 거요.\"")
t("T2_bad", "{0} comes up the stairs and stands across from you.\n\"Against {p}. Because of \"{1}\". Heaven should know.\"", "{0}登上云梯，站在你对面。\n“我指证{p}。因为《{1}》。天应该知道。”", "{0}이(가) 계단을 올라 당신 맞은편에 선다.\n\"{p}에게 불리한 증언을 하겠소. 「{1}」 때문에. 하늘은 알아야 하오.\"")
t("T2_A_good", "{0} comes up the stairs, a sword at her back.\n\"I came because you would have come for me.\"", "{0}背着剑登上云梯。\n“我来，是因为换作是我，你也会来。”", "{0}이(가) 검을 등에 메고 계단을 오른다.\n\"당신이라면 나를 위해 왔을 테니까, 나도 왔소.\"")
t("T2_A_bad", "{0} comes up the stairs and does not look at you.\n\"You handed me over. I have not forgotten the cold of that cell.\"", "{0}登上云梯，看都不看你一眼。\n“你把我交了出去。那间牢房的冷，我一直没忘。”", "{0}이(가) 계단을 오르며 당신을 쳐다보지도 않는다.\n\"당신은 나를 넘겼소. 그 감옥의 냉기를 아직 잊지 못했소.\"")
t("T2_B_good", "{0} puffs up the stairs, out of breath.\n\"I'm here as a creditor. Also as a friend. Mostly creditor.\"", "{0}气喘吁吁地爬上云梯。\n“我是以债主身份来的。也算朋友。主要是债主。”", "{0}이(가) 숨을 헐떡이며 계단을 오른다.\n\"채권자로서 왔소. 친구로서도. 주로 채권자로.\"")
t("T2_B_bad", "{0} climbs the stairs with a ledger under his arm.\n\"I have it all written down, Heaven. Every coin.\"", "{0}夹着账本爬上云梯。\n“天啊，我全都记着呢。每一文钱。”", "{0}이(가) 장부를 끼고 계단을 오른다.\n\"하늘이여, 전부 적어 두었소. 동전 한 닢까지.\"")
t("T2_G_good", "{0} takes the stairs two at a time.\n\"If anyone gets to beat {p}, it's me. Not Heaven.\"", "{0}一步两级地冲上云梯。\n“要打败{p}的也只能是我。轮不到天。”", "{0}이(가) 계단을 두 칸씩 뛰어오른다.\n\"{p}을(를) 이길 자는 나뿐이오. 하늘이 아니라.\"")
t("T2_G_bad", "{0} leans on the rail of the stairs.\n\"I'll speak against you. Not because you were wrong. Because I lost.\"", "{0}倚在云梯栏杆上。\n“我要指证你。不是因为你错了，是因为我输了。”", "{0}이(가) 계단 난간에 기댄다.\n\"당신에게 불리하게 말하겠소. 당신이 틀려서가 아니라, 내가 졌으니까.\"")
t("T2_H_good", "{0} comes up with a covered basket.\n\"I brought dumplings. Heaven looked hungry.\"", "{0}提着盖好的篮子上来。\n“我带了饺子。天看起来饿了。”", "{0}이(가) 덮개 씌운 바구니를 들고 온다.\n\"만두를 가져왔소. 하늘이 배고파 보여서.\"")
t("T2_H_bad", "{0} comes up with ash still on the sleeves.\n\"The inn burned. You were not there.\"", "{0}袖子上还沾着灰走上来。\n“客栈烧了。你不在。”", "{0}이(가) 소매에 재를 묻힌 채 올라온다.\n\"객잔이 탔소. 당신은 거기 없었지.\"")
t("T2_E_good", "{0} comes up with a pot of herbs.\n\"Teacher, the first lesson of the garden was patience. I brought it.\"", "{0}捧着一盆草药上来。\n“师父，园子的第一课是耐心。我把它带来了。”", "{0}이(가) 약초 화분을 들고 올라온다.\n\"스승님, 약초밭의 첫 가르침은 인내였죠. 그걸 가져왔어요.\"")
t("T2_E_bad", "{0} comes up and stops halfway.\n\"You promised to visit. I waited three times.\"", "{0}走到一半停了下来。\n“你答应过来看我。我等了三次。”", "{0}이(가) 계단 중간에서 멈춘다.\n\"보러 오겠다고 약속했잖아요. 세 번이나 기다렸어요.\"")
t("T2_J_good", "{0} comes up the stairs, black fire quiet in one hand.\n\"Ask them about me. I'm alive because of {p}.\"", "{0}登上云梯，掌心的黑火安静地燃着。\n“问问他们我的事。我活着，是因为{p}。”", "{0}이(가) 손에 검은 불을 조용히 품은 채 계단을 오른다.\n\"나에 대해 물어보시오. 내가 살아 있는 건 {p} 덕분이오.\"")
t("T2_J_bad", "{0} stands at the back of the stairs and says nothing. The black fire says enough.", "{0}站在云梯最后面，一言不发。黑火已经说明了一切。", "{0}은(는) 계단 맨 뒤에 서서 아무 말도 하지 않는다. 검은 불이 충분히 말해 준다.")
t("T2_o1", "Thank them", "道谢", "고맙다고 한다")
t("T2_o2", "Say nothing", "沉默", "아무 말도 하지 않는다")
t("T2_none", "Nobody comes up the stairs for a long time. Then your companion, your children, your oldest enemy - whoever is left.", "很久都没人登上云梯。然后是你的道侣、你的孩子、你最老的敌人——还剩下的人。", "오랫동안 아무도 계단을 오르지 않는다. 그러다 당신의 도려, 자식들, 가장 오래된 적 - 남은 이들이 온다.")
t("T2_kin", "{0}, an elder of the {1}, comes up the stairs.\n\"Your blood vouches for you.\"", "{0}，{1}的一位长老，登上云梯。\n“你的血脉为你担保。”", "{1}의 장로 {0}이(가) 계단을 오른다.\n\"당신의 혈맥이 당신을 보증하오.\"")
t("T2_foe_bad", "{0}, an elder of the {1}, comes up the stairs.\n\"My people remember you. Not fondly.\"", "{0}，{1}的一位长老，登上云梯。\n“我族记得你。不是什么好记忆。”", "{1}의 장로 {0}이(가) 계단을 오른다.\n\"우리 종족은 당신을 기억하오. 좋게는 아니고.\"")
t("T2_foe_good", "{0}, an elder of the {1}, comes up the stairs.\n\"My people trade with yours. We speak for you.\"", "{0}，{1}的一位长老，登上云梯。\n“我族与你族通商。我们为你作证。”", "{1}의 장로 {0}이(가) 계단을 오른다.\n\"우리 종족은 당신 종족과 교역하오. 당신 편에서 말하겠소.\"")
t("T2_end", "{V}: \"{0} for, {1} against. Heaven has heard.\"\nHe turns a page. He turns it back. His face goes pale.", "{V}：“{0}人支持，{1}人反对。天已听到。”\n他翻过一页，又翻回来，脸色发白。", "{V}: \"찬성 {0}, 반대 {1}. 하늘이 들었소.\"\n그가 한 장을 넘긴다. 다시 되넘긴다. 얼굴이 하얗게 질린다.")
t("T3_1", "{V}: \"There is a page missing. Your page. The one with the ending on it.\"", "{V}：“少了一页。你的那一页。写着结局的那一页。”", "{V}: \"한 장이 없소. 당신 페이지. 결말이 적힌 그 장이.\"")
t("T3_thief_L", "Ink drips upward from the torn edge, toward the horizon.\n{V}: \"It's your heart demon. It liked the page. It thinks it wrote it.\"", "墨汁从撕破的边缘向上滴，流向天边。\n{V}：“是你的心魔。它喜欢那一页。它以为是它写的。”", "찢긴 가장자리에서 먹물이 위로, 지평선을 향해 떨어진다.\n{V}: \"당신의 심마요. 그 장이 마음에 들었나 보오. 자기가 썼다고 생각하지.\"")
t("T3_thief_K", "Ink drips upward from the torn edge, crackling with lightning.\n{V}: \"Your thunder remnant. Old men hold grudges.\"", "墨汁从撕破的边缘向上滴，噼啪闪着雷光。\n{V}：“是你那雷劫残魂。老家伙都记仇。”", "찢긴 가장자리에서 먹물이 번개를 튀기며 위로 떨어진다.\n{V}: \"당신의 뇌겁 잔혼이오. 늙은이들은 원한을 품는 법이지.\"")
t("T3_thief_ink", "Ink drips upward from the torn edge and gathers into a shape.\n{V}: \"An Ink Shade. Heaven's paperwork makes them, sometimes. Our fault. Sorry.\"", "墨汁从撕破的边缘向上滴，聚成一个人形。\n{V}：“墨影。天庭的公文有时会生出这东西。是我们的错。抱歉。”", "찢긴 가장자리에서 먹물이 위로 떨어져 형체를 이룬다.\n{V}: \"묵영이오. 하늘의 서류가 가끔 이런 걸 만들지. 우리 잘못이오. 미안하오.\"")
t("T3_o1", "Chase the page", "追回那一页", "그 장을 쫓는다")
t("T3_won", "The shape tears apart. The page flutters back into the scroll, a little crumpled.\n{V}: \"I'll iron it.\"", "那人形被撕碎了。那一页飘回书卷，有点皱。\n{V}：“我回头熨一熨。”", "형체가 찢겨 나간다. 그 장이 조금 구겨진 채 두루마리로 날아 돌아온다.\n{V}: \"다려 두겠소.\"")
t("T3_lost", "The shape slips away into the clouds with your page. You wake on the ground, a year later.", "那人形带着你的那一页溜进云里。你醒来时躺在地上，已过了一年。", "형체가 당신의 장을 들고 구름 속으로 빠져나간다. 깨어 보니 땅 위, 일 년이 지났다.")
t("T3_late", "{V}: \"We wrote you a new page. It is... shorter.\"", "{V}：“我们给你重写了一页。就是……短了点。”", "{V}: \"새로 한 장 써 드렸소. 좀... 짧소.\"")
t("T4_1", "The sky at your breakthrough is not grey. It is gold, and it is reading.", "你突破时的天空不是灰的。是金的，而且它在阅读。", "돌파하는 당신 위의 하늘은 잿빛이 아니다. 금빛이고, 읽고 있다.")
t("T4_2", "{V} puts the abacus down, for once.\n{V}: \"Cultivator {p}. The Register will now take your name, or not. You have a say. Few do.\"", "{V}难得地放下了算盘。\n{V}：“修士{p}。名册现在要收下你的名字，或者不收。你有发言权。很少有人有。”", "{V}이(가) 웬일로 주판을 내려놓는다.\n{V}: \"수사 {p}. 이제 명부가 당신 이름을 올리거나, 올리지 않을 거요. 당신에게 발언권이 있소. 드문 일이지.\"")
t("T4_o1", "\"Write my name.\"", "“写上我的名字。”", "\"내 이름을 적어라.\"")
t("T4_o2", "\"Tear the page out.\"", "“把那一页撕了。”", "\"그 장을 찢어라.\"")
t("T4_o3", "\"Not yet. I'm not done here.\"", "“还不是时候。我在这里还没完。”", "\"아직이다. 여기서 할 일이 남았다.\"")
t("T4_storm", "The gold turns to lightning. {0} of the witnesses step into it beside you; {1} add their strikes to it.", "金光化作雷霆。{0}位证人站进雷中与你并肩；{1}位证人为它添了雷击。", "금빛이 번개로 변한다. 증인 {0}명이 당신 곁으로 들어서고, {1}명이 벼락을 더한다.")
t("T4_after", "{V}: \"Well. That was my lunch gone. Goodbye, {p}. Or good morning. One of those.\"", "{V}：“好了。我的午饭也没了。再见，{p}。或者早上好。随便哪个。”", "{V}: \"자. 내 점심도 날아갔군. 잘 가시오, {p}. 아니면 좋은 아침. 둘 중 하나.\"")
t("T4_lost", "The lightning throws you down. When you wake, the sky is grey again, and the verdict is postponed.", "雷霆把你击倒。醒来时，天空又是灰的，裁决被推迟了。", "번개가 당신을 쓰러뜨린다. 깨어나니 하늘은 다시 잿빛이고, 판결은 미뤄졌다.")
t("endT_Registered", "Your name is written in gold. Somewhere above the clouds a bell rings once, for you.\n{V}: \"Immortal of the Register. Try not to make me regret the paperwork.\"", "你的名字以金字写下。云端之上某处，一口钟为你响了一声。\n{V}：“仙籍中人。尽量别让我后悔办了这份手续。”", "당신의 이름이 금빛으로 적힌다. 구름 위 어딘가에서 종이 한 번, 당신을 위해 울린다.\n{V}: \"선적의 선인. 이 서류 처리한 걸 후회하게 만들지 마시오.\"")
t("endT_Torn", "You tear the page out. The gold sky shudders and lets you through anyway, furious.\n{V}: \"Nobody has ever... I will need a new form for this.\"", "你撕下了那一页。金色的天空震颤着，却还是放你过去了，怒不可遏。\n{V}：“从来没有人……我得为这个新做一张表。”", "당신이 그 장을 찢어 낸다. 금빛 하늘이 떨더니, 분노하면서도 당신을 통과시킨다.\n{V}: \"아무도 이런 적이... 새 양식이 필요하겠군.\"")
t("endT_Mortal", "{V} rolls the scroll up, slowly.\n{V}: \"Not yet, then. I will keep your file on my desk. It is a big desk.\"", "{V}慢慢卷起书卷。\n{V}：“那就还不是时候。我把你的卷宗放在我桌上。我的桌子很大。”", "{V}이(가) 두루마리를 천천히 만다.\n{V}: \"아직이군. 당신 서류는 내 책상에 두겠소. 책상이 크오.\"")
t("end_T_Registered", "Immortal of the Register", "仙籍中人", "선적의 선인")
t("end_T_Torn", "Ledger Torn", "撕毁天书", "찢긴 천서")
t("end_T_Mortal", "Mortal by Choice", "甘为凡尘", "스스로 남은 자")
t("T_enforcer", "An Enforcer of Heaven has come down for the one who tore the Ledger.", "一位天庭执法者为撕毁天书之人降临了。", "천서를 찢은 자를 위해 천계의 집행자가 내려왔다.")
t("T_gift", "{V} drops by with tea and a parcel from above: {0}.", "{V}带着茶和天上来的包裹顺路来访：{0}。", "{V}이(가) 차와 하늘에서 온 꾸러미를 들고 들른다: {0}.")

# ================================================================ U The First Blood
t("name_U", "The First Blood", "血祖", "혈조")
t("task_U0", "The moon is red. Something under the world says your name.", "月亮是红的。世界之下有什么在呼唤你的名字。", "달이 붉다. 세계 아래 무언가가 당신의 이름을 부른다.")
t("task_U1", "The great powers gather on a new mountain (within 1 year).", "各方强者聚集在一座新出现的山上（一年内）。", "강자들이 새로 솟은 산에 모인다 (1년 안).")
t("task_U2", "Answer the black arrow of {E} (within 2 years).", "回应{E}的黑箭（两年内）。", "{E}의 검은 화살에 답하라 (2년 안).")
t("task_U3", "Go down through the seal at the bottom of the sea (within 3 years).", "穿过海底的封印下去（三年内）。", "바다 밑 봉인을 지나 내려가라 (3년 안).")
t("task_U4", "Face the First Ancestor.", "面对血祖。", "혈조와 마주하라.")
t("U0_1", "The moon rises red. In every town, every cultivator dreams the same dream at once.", "月亮升起，是红色的。每座城里，每个修士在同一时刻做了同一个梦。", "달이 붉게 떠오른다. 모든 마을에서 모든 수사가 동시에 같은 꿈을 꾼다.")
t("U0_2", "In the dream your blood burns, and something beneath the world speaks - not your name, an older one.\nThe voice says, \"Child. You have grown so tall. Come home.\"", "梦里你的血在燃烧，世界之下有什么在说话——不是你的名字，而是一个更古老的名字。\n那声音说：“孩子。你长这么高了。回家吧。”", "꿈속에서 피가 타오르고, 세계 아래 무언가가 말한다 - 당신의 이름이 아닌, 더 오래된 이름으로.\n그 목소리가 말한다. \"아이야. 많이도 자랐구나. 집으로 오너라.\"")
t("U0_race_human", "The dream shows you a library where every book lies open.", "梦中出现一座藏书阁，每一本书都摊开着。", "꿈은 모든 책이 펼쳐진 서고를 보여 준다.")
t("U0_race_demon", "The dream shows you a forest that breathes.", "梦中出现一片会呼吸的森林。", "꿈은 숨 쉬는 숲을 보여 준다.")
t("U0_race_devil", "The dream shows you a lake of blood, perfectly still.", "梦中出现一湖血，静得没有一丝波纹。", "꿈은 미동도 없는 피의 호수를 보여 준다.")
t("U0_race_spirit", "The dream shows you the wind, writing your name over and over.", "梦中出现一阵风，一遍遍写着你的名字。", "꿈은 당신의 이름을 거듭 적는 바람을 보여 준다.")
t("U0_race_dragon", "The dream shows you a sky too small for you.", "梦中出现一片容不下你的天空。", "꿈은 당신에게 너무 작은 하늘을 보여 준다.")
t("U0_race_ghost", "The dream shows you your own grave, empty, waiting.", "梦中出现你自己的坟墓，空的，等着。", "꿈은 비어 있는 채 기다리는 당신의 무덤을 보여 준다.")
t("U0_3", "You wake. Far away, the beasts near the sea howl all night, and they sound stronger than yesterday.", "你醒了。远处海边的妖兽嚎了一整夜，听起来比昨天更强了。", "깨어난다. 멀리 바닷가의 요수들이 밤새 울부짖는데, 어제보다 강해진 소리다.")
t("U1_1", "The great powers meet on a mountain that was not there yesterday. Sect masters, town masters, old monsters who have not left their caves in a century.", "各方强者聚在一座昨天还不存在的山上。宗主、城主，还有百年未出洞府的老怪物。", "강자들이 어제는 없던 산에 모인다. 종주, 성주, 백 년 동안 동부를 떠나지 않던 노괴들까지.")
t("U1_2", "{E} arrives last and does not bow.\n{E}: \"So {p} came too. Good. Someone has to be blamed when this goes wrong.\"", "{E}最后一个到，也不行礼。\n{E}：“{p}也来了。很好。事情搞砸的时候总得有人背锅。”", "{E}이(가) 마지막으로 도착해 인사도 하지 않는다.\n{E}: \"{p}도 왔군. 좋아. 일이 틀어지면 누군가는 책임을 져야 하니까.\"")
t("U1_2_mr", "{E} arrives last, with the {0}, and does not bow.\n{E}: \"The {0} sit where they always sit - apart. Ask your {1} friends why.\"", "{E}带着{0}最后到场，也不行礼。\n{E}：“{0}一向坐在老地方——远离众人。去问问你那些{1}朋友为什么。”", "{E}이(가) {0}와(과) 함께 마지막으로 도착해 인사도 하지 않는다.\n{E}: \"{0}은(는) 늘 앉던 곳에 앉지 - 따로. 이유는 당신의 {1} 친구들에게 물어보시오.\"")
t("U1_o1", "\"I'll lead.\"", "“我来领头。”", "\"내가 이끌겠다.\"")
t("U1_o2", "\"I'll follow.\"", "“我跟着。”", "\"따르겠다.\"")
t("U1_o3", "\"I'll go alone.\"", "“我自己去。”", "\"혼자 가겠다.\"")
t("U1_laugh", "Laughter goes round the mountain.\n{E}: \"Lead? Then prove it. Here, now, in front of everyone.\"", "笑声在山间传开。\n{E}：“领头？那就证明给我看。就在这里，现在，当着所有人的面。”", "산에 웃음소리가 돈다.\n{E}: \"이끈다고? 그럼 증명하시오. 여기서, 지금, 모두 앞에서.\"")
t("U1_lead", "The council falls silent, then follows your plan. {E} watches you with narrowed eyes.", "众人安静下来，然后照你的计划行事。{E}眯着眼看着你。", "회의가 조용해지더니 당신의 계획을 따른다. {E}이(가) 눈을 가늘게 뜨고 당신을 본다.")
t("U1_follow", "You stand with the others. The council argues until dawn and decides nothing, which is the usual.", "你和其他人站在一起。会议吵到天亮，什么也没决定，一如往常。", "당신은 다른 이들과 함께 선다. 회의는 새벽까지 다투다 아무것도 정하지 못한다. 늘 그렇듯.")
t("U1_alone", "You leave the mountain before the council ends. Behind you, {E} laughs.", "会议还没散你就下了山。身后传来{E}的笑声。", "회의가 끝나기 전에 산을 떠난다. 뒤에서 {E}이(가) 웃는다.")
t("U1_late", "The council goes down into the sea without you. Half of them do not come back up.", "会议没等你就下海去了。一半的人没再上来。", "회의는 당신 없이 바다로 내려갔다. 절반이 돌아오지 못했다.")
t("U2_1", "A black arrow sinks into the wall beside you. A message is tied to it: \"Come alone. Bring your blood.\"", "一支黑箭钉进你身旁的墙里，箭上绑着一张字条：“一个人来。带上你的血。”", "검은 화살이 당신 옆 벽에 박힌다. 쪽지가 묶여 있다: \"혼자 오시오. 피를 가지고.\"")
t("U2_2", "{E}: \"The Ancestor wants one blood to swallow the others. I mean to make sure it is mine. Which means yours goes first. Nothing personal. Well - a little personal.\"", "{E}：“血祖要一种血吞掉其他所有的血。我要确保那是我的。也就是说，你的得先走。不针对你。好吧——有一点针对。”", "{E}: \"혈조는 하나의 피가 나머지를 삼키길 원하오. 그게 내 피가 되게 할 거요. 즉 당신 피가 먼저 가야 한다는 뜻이지. 개인적인 감정은 없소. 뭐 - 조금은 있고.\"")
t("U2_2_mr", "{E}: \"My {0} were here before your {1}. We will be here after.\"", "{E}：“我们{0}比你们{1}先到这里。也会比你们留得更久。”", "{E}: \"우리 {0}은(는) 당신네 {1}보다 먼저 여기 있었소. 이후에도 있을 거요.\"")
t("U2_o1", "\"Then fight me.\"", "“那就跟我打。”", "\"그럼 나와 싸워라.\"")
t("U2_o2", "\"Or we go down together.\"", "“或者我们一起下去。”", "\"아니면 함께 내려가자.\"")
t("U2_o3", "\"Your blood can go first.\"", "“你的血可以先走。”", "\"네 피가 먼저 가면 되겠군.\"")
t("U2_won", "{E} kneels in the dust, breathing hard.\n{E}: \"Well? Finish it, or don't. I won't beg.\"", "{E}跪在尘土里，大口喘气。\n{E}：“怎样？动手，或者别动手。我不会求饶。”", "{E}이(가) 먼지 속에 무릎 꿇고 거칠게 숨을 쉰다.\n{E}: \"그래서? 끝내든지, 말든지. 빌지는 않겠소.\"")
t("U2_won_o1", "Spare them", "饶了对方", "살려 준다")
t("U2_won_o2", "Finish it", "了结", "끝낸다")
t("U2_spared", "{E} gets up and spits out blood.\n{E}: \"Fine. I owe you one. I hate that.\"", "{E}站起来，吐出一口血。\n{E}：“好吧。我欠你一次。我讨厌这样。”", "{E}이(가) 일어나 피를 뱉는다.\n{E}: \"좋소. 하나 빚졌군. 그게 싫소.\"")
t("U2_ended", "{E} falls and does not rise. The black arrow in your wall rots away by morning.", "{E}倒下，再也没起来。墙上的黑箭到早上就朽烂了。", "{E}이(가) 쓰러져 다시 일어나지 않는다. 벽의 검은 화살은 아침이 되자 썩어 없어진다.")
t("U2_lost", "You wake alone. {E} has gone down to the seal without you.", "你独自醒来。{E}已经撇下你去了封印。", "홀로 깨어난다. {E}은(는) 당신을 두고 봉인으로 내려갔다.")
t("U2_oath", "{E} cuts a palm and holds it out.\n{E}: \"A blood oath, then. If you betray me, I'll know - it's my blood too, apparently.\"", "{E}划破手掌伸了过来。\n{E}：“那就歃血为盟。你要是背叛我，我会知道的——看来这也是我的血。”", "{E}이(가) 손바닥을 베어 내민다.\n{E}: \"그럼 혈맹이오. 배신하면 알게 될 거요 - 이것도 내 피인 모양이니.\"")
t("U2_betray", "You hand {E} to the servants of the Ancestor, red threads and all. The sound they make going down will stay with you.", "你把{E}交给了血祖的仆从，连同那些红线一起。他们被拖下去时发出的声音，会一直留在你心里。", "당신은 {E}을(를) 붉은 실째로 혈조의 하수인들에게 넘긴다. 끌려 내려가며 내는 소리가 오래 남을 것이다.")
t("U3_1", "The seal is a door at the bottom of the sea, and it is open. Things made of blood come up the steps to meet you.", "封印是海底的一扇门，而它开着。血做成的东西沿着台阶上来迎接你。", "봉인은 바다 밑의 문이었고, 열려 있다. 피로 빚은 것들이 계단을 올라와 당신을 맞는다.")
t("U3_1_o1", "Fight your way down", "一路杀下去", "싸우며 내려간다")
t("U3_2", "Deeper, you find {K}, half drained, tied with red threads that pulse like veins.\n{K}: \"I came to help. That went... less well than planned.\"", "再往深处，你找到了{K}，血被抽去一半，身上缠着像血管一样跳动的红线。\n{K}：“我是来帮忙的。结果……没按计划来。”", "더 깊은 곳에서 혈관처럼 뛰는 붉은 실에 묶인 채 피를 반쯤 빼앗긴 {K}을(를) 찾는다.\n{K}: \"도우러 왔는데요. 계획보다... 좀 안 풀렸어요.\"")
t("U3_o1", "\"Hold on.\" (your own blood for them)", "“撑住。”（用你的血换对方的）", "\"버텨.\" (당신의 피를 대신 준다)")
t("U3_o2", "\"{E}, carry them up.\"", "“{E}，把人带上去。”", "\"{E}, 데리고 올라가.\"")
t("U3_o3", "\"Later.\"", "“等会儿再说。”", "\"나중에.\"")
t("U3_hold", "You cut the threads and give {K} your blood until the colour comes back. You will feel it for years.", "你割断红线，把自己的血渡给{K}，直到对方脸上恢复血色。这会让你虚弱好几年。", "실을 끊고 {K}의 얼굴에 핏기가 돌 때까지 당신의 피를 준다. 몇 년은 그 여파를 느낄 것이다.")
t("U3_carry", "{E} throws {K} over a shoulder without a word and climbs back up. You go on alone.", "{E}二话不说把{K}扛上肩，往回爬。你独自继续往下。", "{E}이(가) 말없이 {K}을(를) 어깨에 들쳐 메고 다시 올라간다. 당신은 혼자 계속 간다.")
t("U3_later", "You go on. When you come back, {K} is alive, but the threads took half of the years they had left.", "你继续往下。等你回来时，{K}还活着，但红线带走了对方剩下寿元的一半。", "계속 내려간다. 돌아왔을 때 {K}은(는) 살아 있지만, 실이 남은 수명의 절반을 가져갔다.")
t("U3_lost", "The blood things drag you back to the surface. The door is still open. You will have to go down again.", "血做成的东西把你拖回了海面。那扇门还开着。你得再下去一次。", "피로 빚은 것들이 당신을 수면으로 끌어 올린다. 문은 아직 열려 있다. 다시 내려가야 한다.")
t("U4_1", "At the bottom there is no monster. There is a heart, as big as a town, still beating.", "最底下没有怪物。只有一颗心脏，大得像一座城，仍在跳动。", "맨 밑에는 괴물이 없다. 마을만 한 심장 하나가, 아직 뛰고 있다.")
t("U4_2", "The voice says, \"Child. Every war you ever fought was between my fingers. Give your blood back, and there will be no more fingers. Only a hand.\"", "那声音说：“孩子。你打过的每一场仗，都发生在我的指缝之间。把你的血还给我，就再也没有手指之分，只有一只手。”", "그 목소리가 말한다. \"아이야. 네가 치른 모든 전쟁은 내 손가락 사이에서 벌어졌다. 피를 돌려주면 더는 손가락이 없을 것이다. 하나의 손만.\"")
t("U4_o1", "\"Become one.\"", "“合而为一。”", "\"하나가 되자.\"")
t("U4_o2", "\"Sleep again.\"", "“再睡吧。”", "\"다시 잠들어라.\"")
t("U4_o3", "\"No. I'll take yours.\"", "“不。我要拿走你的。”", "\"아니. 네 것을 가져가겠다.\"")
t("U4_price", "The seal will hold only if someone pays for it with their years.", "只有有人用寿元来偿付，封印才会稳固。", "누군가 수명으로 값을 치러야만 봉인이 버틴다.")
t("U4_price_o1", "Pay 300 years yourself", "自己付三百年寿元", "직접 300년을 치른다")
t("U4_price_o2", "Let {E} pay", "让{E}来付", "{E}에게 치르게 한다")
t("U4_sacrifice", "{E}: \"Don't look at me like that. I'd have hated a world without races. Who would I despise?\"", "{E}：“别那样看着我。没有种族之分的世界，我会恨死的。那我还能鄙视谁？”", "{E}: \"그런 눈으로 보지 마시오. 종족이 없는 세상은 질색이었을 거요. 그럼 누굴 경멸하겠소?\"")
t("U4_lost", "The heart beats once, and the sea throws you out. It is still waiting.", "心脏跳了一下，大海把你抛了出去。它还在等。", "심장이 한 번 뛰고, 바다가 당신을 내던진다. 그것은 아직 기다리고 있다.")
t("endU_United", "The heart stops, and every bloodline in the world feels a little less alone.", "心脏停止了跳动，世上每一条血脉都觉得不再那么孤单。", "심장이 멈추고, 세상의 모든 혈맥이 조금 덜 외로워진다.")
t("endU_Sealed", "The door closes. A thousand years, at least. Shrines go up in every town to the one who paid.", "门关上了。至少一千年。每座城里都为付出代价的人建起了祠堂。", "문이 닫힌다. 적어도 천 년. 모든 마을에 값을 치른 이를 기리는 사당이 선다.")
t("endU_Primordial", "The heart breaks, and its blood runs into you. The world grows quiet around you, the way a forest does when a tiger passes.", "心脏碎了，它的血涌入你体内。世界在你周围安静下来，就像老虎经过时的森林。", "심장이 부서지고 그 피가 당신에게 흘러든다. 호랑이가 지날 때의 숲처럼, 세상이 당신 주위에서 조용해진다.")
t("end_U_United", "United Blood", "万血归一", "하나 된 피")
t("end_U_Sealed", "Sealed Again", "重封血祖", "다시 봉인")
t("end_U_Primordial", "Primordial", "始祖之血", "시원의 피")

# ================================================================ V The Weighing Bell (merit)
t("name_V", "The Weighing Bell", "称德钟", "칭덕종")
t("task_V0", "An old monk's bell rang for you. Hear what {M} asks.", "一位老僧的钟为你而鸣。听听{M}的请求。", "늙은 승려의 종이 당신을 위해 울렸다. {M}의 부탁을 들어라.")
t("task_V1", "Carry the bell to the starving town (within 2 years).", "把钟带去那座闹饥荒的城（两年内）。", "굶주리는 마을에 종을 가져가라 (2년 안).")
t("task_V2", "Someone sells merit by the ounce: deal with {X} (within 2 years).", "有人按两卖功德：解决{X}的事（两年内）。", "누군가 공덕을 근 단위로 판다: {X}을(를) 처리하라 (2년 안).")
t("task_V3", "The bell has gone silent. {M} is dying.", "钟不响了。{M}快不行了。", "종이 침묵했다. {M}이(가) 죽어 간다.")
t("task_V4", "The last ring.", "最后一响。", "마지막 울림.")
t("V0_1", "An old monk with a cracked bowl stops you on the road. The bronze bell on his back rings by itself.\n{M}: \"It does not do that for everyone. It weighs what a person has done, and it rang. Will you carry it a while? My back is old.\"", "一个端着裂碗的老和尚在路上拦住你。他背上的铜钟自己响了。\n{M}：“它不是对谁都响的。它称一个人做过的事，而它响了。能替我背一阵子吗？我的背老了。”", "금 간 바리때를 든 늙은 승려가 길에서 당신을 멈춰 세운다. 그의 등에 멘 청동 종이 저절로 울린다.\n{M}: \"이 종은 아무에게나 울리지 않소. 사람이 한 일을 다는데, 울렸소. 잠시 들어 주겠소? 내 등이 늙었소.\"")
t("V0_1_o1", "Carry the bell", "背起钟", "종을 멘다")
t("V0_1_o2", "\"Find someone else.\"", "“去找别人吧。”", "\"다른 사람을 찾으시오.\"")
t("V1_1", "The bell leads you to a town where the granaries are full and the streets are starving. The rich have locked their doors.", "钟把你引到一座城：粮仓是满的，街上的人却在挨饿。富户们都锁上了门。", "종이 당신을 곡창은 가득한데 거리는 굶주리는 마을로 이끈다. 부자들은 문을 걸어 잠갔다.")
t("V1_1_o1", "Buy grain for the town ({0} spirit stones)", "替全城买粮（{0}灵石）", "마을을 위해 곡식을 산다 (영석 {0})")
t("V1_1_o2", "Hand out your own herbs (5)", "分发你自己的草药（5株）", "당신의 약초를 나눠 준다 (5개)")
t("V1_1_o3", "Shame the hoarders into opening their doors", "逼那些囤粮的人开门", "사재기꾼들을 망신 줘 문을 열게 한다")
t("V1_noherbs", "Not enough herbs in your bag.", "你的储物袋里草药不够。", "주머니에 약초가 부족하다.")
t("V1_paid", "Carts of grain roll in. The bell rings, softly, the whole way.", "一车车粮食运进城。一路上，钟都在轻轻地响。", "곡식 수레가 들어온다. 내내 종이 은은하게 울린다.")
t("V1_herbs", "Your herbs go into a hundred pots of thin soup. It is not much. The bell rings anyway.", "你的草药被熬进了一百锅稀汤里。不算多。钟还是响了。", "당신의 약초가 백 개의 묽은 국 냄비에 들어간다. 많지는 않다. 그래도 종이 울린다.")
t("V1_shamed", "The chief hoarder loses a spar in front of the whole street and opens his granary with a very red face.", "最大的囤粮户当着整条街的面输了一场切磋，满脸通红地打开了粮仓。", "최대 사재기꾼이 온 거리 앞에서 대련에 지고, 얼굴이 시뻘개져서 곡창을 연다.")
t("V1_late", "By the time you come, the town has buried its dead. The bell does not ring.", "等你赶到，城里已经埋完了死人。钟没有响。", "당신이 왔을 때 마을은 이미 죽은 이들을 묻었다. 종은 울리지 않는다.")
t("V2_1", "In the next town a crowd queues in front of a stall. A banner reads: \"MERIT - by the ounce. Sins washed while you wait.\"", "下一座城里，人们在一个摊位前排着长队。幡上写着：“功德——按两出售。现场洗清罪孽。”", "다음 마을에서 사람들이 노점 앞에 줄을 서 있다. 깃발에 적혀 있다: \"공덕 - 근 단위 판매. 기다리는 동안 죄를 씻어 드립니다.\"")
t("V2_2", "{X}: \"Ah, a fellow believer! For you, a discount. Or - better - a partnership. Your face, my tokens. We'd make a fortune.\"", "{X}：“啊，同道中人！给你打个折。或者——更好的——合伙。你的面子，我的功德牌。我们能发大财。”", "{X}: \"아, 동지시군! 당신에겐 할인해 드리지. 아니 - 더 좋게 - 동업합시다. 당신 얼굴, 내 공덕패. 한밑천 잡을 거요.\"")
t("V2_o1", "Expose the fraud", "揭穿骗局", "사기를 폭로한다")
t("V2_o2", "\"Partners, then.\"", "“那就合伙。”", "\"그럼 동업하지.\"")
t("V2_o3", "Let it be", "随他去", "내버려 둔다")
t("V2_exposed", "{X} loses in front of the queue, and the queue takes its money back. {X} looks at you the way people look at a debt.", "{X}当着排队的人输了，排队的人把钱拿了回去。{X}看你的眼神，像在看一笔债。", "{X}이(가) 줄 선 사람들 앞에서 지고, 사람들은 돈을 되찾는다. {X}은(는) 빚을 보듯 당신을 본다.")
t("V2_partner", "The tokens sell twice as fast with your face on the banner. The bell on your back is very quiet.", "幡上有了你的脸，功德牌卖得快了一倍。你背上的钟一声不响。", "깃발에 당신 얼굴이 붙자 공덕패가 두 배로 팔린다. 등의 종은 아주 조용하다.")
t("V2_letbe", "You walk past. The queue does not get shorter.", "你走了过去。队伍没有变短。", "당신은 지나간다. 줄은 줄어들지 않는다.")
t("V3_1", "{M} lies on a mat by the road, very light now.\n{M}: \"It stopped ringing, didn't it? It rings for what no one sees. Everything you did, someone saw.\"", "{M}躺在路边的草席上，已经轻得像一片叶子。\n{M}：“它不响了，是不是？它只为没人看见的事而响。你做的每件事，都有人看见了。”", "{M}이(가) 길가 멍석 위에 누워 있다. 이제는 아주 가볍다.\n{M}: \"울리지 않지요? 이 종은 아무도 보지 않는 일에만 울리오. 당신이 한 일은 모두 누군가 보았소.\"")
t("V3_o1", "Give five years of your life to a dying stranger, and tell no one", "把五年寿元给一个垂死的陌生人，不告诉任何人", "죽어 가는 낯선 이에게 수명 5년을 주고 아무에게도 말하지 않는다")
t("V3_o2", "Do a great deed in the town square, loudly", "在城中广场上大张旗鼓地行一件善事", "마을 광장에서 요란하게 큰 선행을 한다")
t("V3_o3", "\"I'm done carrying your bell.\"", "“我不想再背你的钟了。”", "\"당신 종은 그만 메겠소.\"")
t("V3_unseen", "Nobody sees it. In the night the bell rings once, so softly only you hear it.", "没有人看见。夜里，钟响了一声，轻得只有你听得见。", "아무도 보지 못했다. 밤에 종이 한 번, 당신만 들을 만큼 작게 울린다.")
t("V3_seen", "The square cheers. The bell stays silent. {M} smiles a little sadly.", "广场上一片欢呼。钟依然沉默。{M}有些伤感地笑了笑。", "광장이 환호한다. 종은 침묵한다. {M}이(가) 조금 쓸쓸하게 웃는다.")
t("V3_refused", "You set the bell down by the mat. {M} nods, as if expecting it.", "你把钟放在草席旁。{M}点点头，像是早就料到了。", "당신은 종을 멍석 옆에 내려놓는다. {M}은(는) 예상했다는 듯 고개를 끄덕인다.")
t("V4_1", "The bell rings one last time for {M}, and {M} is gone with it.", "钟为{M}响了最后一声，{M}随之而去。", "종이 {M}을(를) 위해 마지막으로 울리고, {M}은(는) 그 소리와 함께 떠난다.")
t("endV_Saint", "People you never met light lamps for you without knowing why. The bell is yours now, and it rings when no one is looking.", "那些你从未见过的人，不知为何为你点起了灯。钟如今是你的了，它在没人看着的时候响。", "만난 적 없는 사람들이 이유도 모른 채 당신을 위해 등을 밝힌다. 이제 종은 당신 것이고, 아무도 보지 않을 때 울린다.")
t("endV_Keeper", "You keep the bell. It rings rarely, and every time it does, you have earned it.", "你留下了那口钟。它很少响，但每响一次，都是你挣来的。", "당신은 종을 간직한다. 드물게 울리지만, 울릴 때마다 당신이 얻어 낸 것이다.")
t("endV_Hollow", "The bell cracks down the middle. The merit you showed the world was the merit you had - and a little less.", "钟从中间裂开了。你向世人展示的功德，就是你全部的功德——还要少一点。", "종이 한가운데로 금이 간다. 세상에 보인 공덕이 당신이 가진 공덕의 전부였다 - 그보다 조금 적게.")
t("end_V_Saint", "Living Saint", "在世圣人", "살아 있는 성인")
t("end_V_Keeper", "Keeper of the Bell", "守钟人", "종지기")
t("end_V_Hollow", "Hollow Virtue", "空德", "빈 덕")
t("V_keeper_ring", "The bell rang in the night: a deed no one saw was weighed.", "夜里钟响了：一件无人看见的事被称了重。", "밤에 종이 울렸다: 아무도 보지 못한 일이 저울에 올랐다.")

# ================================================================ W The Debt Collector (karma)
t("name_W", "The Debt Collector", "讨债人", "빚 받는 자")
t("task_W0", "The dead walk in your dreams. A collector has come.", "死者在你梦里行走。讨债人来了。", "죽은 이들이 꿈속을 걷는다. 빚 받는 자가 왔다.")
t("task_W1", "Pay the first instalment to {C} (within 2 years).", "向{C}付第一笔债（两年内）。", "{C}에게 첫 할부를 치러라 (2년 안).")
t("task_W2", "Someone you orphaned has come for you: {A} (within 3 years).", "一个被你害成孤儿的人来找你了：{A}（三年内）。", "당신이 고아로 만든 이가 찾아왔다: {A} (3년 안).")
t("task_W3", "{C} offers a bargain.", "{C}提出一笔交易。", "{C}이(가) 거래를 제안한다.")
t("task_W4", "The account is settled.", "账目了结。", "셈이 끝난다.")
t("W0_1", "Every night the same faces come back to you: the ones you killed, standing in a row, waiting politely.", "每晚同样的面孔都会回到你梦里：被你杀死的人，站成一排，客客气气地等着。", "매일 밤 같은 얼굴들이 돌아온다: 당신이 죽인 이들이 한 줄로 서서, 공손히 기다린다.")
t("W0_2", "On the seventh night a thin man in a black hat is at the end of the row, writing.\n{C}: \"Good evening. I collect. Your debts are due - with interest, I'm afraid. It's been a while.\"", "第七夜，队伍末尾多了一个戴黑帽的瘦子，正在写字。\n{C}：“晚上好。我是收账的。你的债到期了——恐怕还有利息。拖了好一阵子了。”", "일곱째 밤, 줄 끝에 검은 갓을 쓴 마른 사내가 무언가를 적고 있다.\n{C}: \"좋은 저녁이오. 나는 수금하는 자요. 당신의 빚이 만기요 - 이자도 붙었소. 꽤 오래됐으니.\"")
t("W0_2_o1", "\"Who are you to collect?\"", "“你凭什么来收？”", "\"네가 뭔데 받으러 와?\"")
t("W0_2_o2", "\"How much?\"", "“多少？”", "\"얼마냐?\"")
t("W0_3", "{C}: \"Nobody, and everybody they left behind. Let's start small. I'll come by for the first instalment.\"", "{C}：“谁也不是，又是他们身后留下的所有人。先从小数目开始吧。我会来收第一笔。”", "{C}: \"아무도 아니면서, 그들이 남긴 모두이기도 하오. 작게 시작합시다. 첫 할부를 받으러 오겠소.\"")
t("W1_1", "{C} is waiting at your door, ledger open.\n{C}: \"First instalment. I accept stones, years, or - if you insist - an argument.\"", "{C}在你门口等着，账本摊开。\n{C}：“第一笔。我收灵石、寿元，或者——如果你坚持的话——吵一架。”", "{C}이(가) 장부를 펼친 채 당신 문 앞에서 기다린다.\n{C}: \"첫 할부요. 영석이나 수명을 받소. 아니면 - 굳이 원한다면 - 한판 붙든지.\"")
t("W1_o1", "Pay in stones ({0})", "用灵石付（{0}）", "영석으로 치른다 ({0})")
t("W1_o2", "Pay with five years of life", "用五年寿元付", "수명 5년으로 치른다")
t("W1_o3", "\"Make me.\"", "“有本事来拿。”", "\"가져가 보시지.\"")
t("W1_paid", "{C} writes a small line in the ledger.\n{C}: \"Received with thanks. The interest, however, keeps running.\"", "{C}在账本上写了一小行。\n{C}：“已收，多谢。不过利息还在继续算。”", "{C}이(가) 장부에 작은 줄 하나를 적는다.\n{C}: \"감사히 받았소. 하지만 이자는 계속 붙소.\"")
t("W1_fight", "The faces of your dreams step out of the ledger to collect in person.", "你梦里的那些面孔从账本里走出来，要亲自讨债。", "꿈속의 얼굴들이 장부에서 걸어 나와 직접 받으러 온다.")
t("W1_late", "{C}: \"Late. I added it to the interest. Everything goes into the interest.\"", "{C}：“迟了。我把它算进利息了。什么都会算进利息。”", "{C}: \"늦었소. 이자에 얹었소. 모든 건 이자로 들어가지.\"")
t("W2_1", "Someone young waits for you in the road, a cheap sword shaking in both hands.", "路上有个年轻人等着你，双手握着一把便宜的剑，剑在发抖。", "길에서 젊은이가 싸구려 검을 두 손으로 떨며 쥐고 당신을 기다린다.")
t("W2_2", "{A}: \"You killed my parent. I've trained every day since. I know I'll lose. I came anyway.\"", "{A}：“你杀了我的爹娘。从那以后我每天都在练。我知道我会输。我还是来了。”", "{A}: \"당신이 내 부모를 죽였어. 그날부터 매일 수련했어. 질 거란 거 알아. 그래도 왔어.\"")
t("W2_o1", "Lower your guard and let them strike", "放下防备，让对方砍", "경계를 풀고 베게 둔다")
t("W2_o2", "\"Then learn properly. From me.\"", "“那就好好学。跟我学。”", "\"그럼 제대로 배워라. 나한테서.\"")
t("W2_o3", "Kill them", "杀了对方", "죽인다")
t("W2_struck", "The blade goes in, not very deep. {A} stares at the blood, then at you, and drops the sword.\n{A}: \"Why didn't you move?\"", "剑刺了进去，不算深。{A}盯着血，又盯着你，剑掉在地上。\n{A}：“你为什么不躲？”", "검이 들어간다, 그리 깊지는 않게. {A}이(가) 피를 보고, 당신을 보고, 검을 떨어뜨린다.\n{A}: \"왜 피하지 않았어?\"")
t("W2_taught", "{A}: \"You're insane.\" A long silence. \"...When do we start?\"", "{A}：“你疯了。”长久的沉默。“……什么时候开始？”", "{A}: \"미쳤어.\" 긴 침묵. \"...언제 시작해?\"")
t("W2_killed", "It is over very quickly. That night there is one more face in the row of your dreams, and it is very young.", "一切结束得很快。那晚，你梦里的队伍里多了一张脸，很年轻。", "아주 빨리 끝난다. 그날 밤 꿈속의 줄에 얼굴 하나가 더 늘었다. 아주 어린 얼굴이.")
t("W3_1", "{C}: \"A bargain, between professionals. Debts can be... transferred. Some poor soul with clean hands takes yours. You walk free. Nobody would know.\"", "{C}：“行家之间做笔交易。债是可以……转让的。随便找个手干净的可怜人替你背。你就自由了。没人会知道。”", "{C}: \"전문가끼리의 거래요. 빚은... 양도할 수 있소. 손이 깨끗한 불쌍한 누군가가 당신 걸 떠안지. 당신은 자유요. 아무도 모를 거요.\"")
t("W3_o1", "\"Do it.\"", "“办吧。”", "\"그렇게 해.\"")
t("W3_o2", "\"No. It's mine.\"", "“不。这是我的债。”", "\"아니. 이건 내 빚이다.\"")
t("W3_yes", "{C} smiles for the first time. Somewhere, a stranger wakes with a weight they cannot name.", "{C}第一次笑了。某个地方，一个陌生人醒来，心口压着一块说不出名字的重石。", "{C}이(가) 처음으로 웃는다. 어딘가에서 낯선 이가 이름 모를 무게를 안고 깨어난다.")
t("W3_no", "{C} closes the ledger, almost respectfully.\n{C}: \"Then we settle it the old way.\"", "{C}合上账本，几乎带着敬意。\n{C}：“那就按老规矩了结。”", "{C}이(가) 거의 존경하는 듯 장부를 덮는다.\n{C}: \"그럼 옛 방식대로 정산합시다.\"")
t("W4_1", "The row of faces in your dreams turns to look at you, one last time.", "你梦里那排面孔最后一次转过来看着你。", "꿈속의 얼굴들이 마지막으로 당신을 돌아본다.")
t("endW_Atoned", "One by one the faces nod and walk away. The last to go is {C}, who tips his black hat.", "那些面孔一个接一个点头离去。最后离开的是{C}，他抬了抬黑帽。", "얼굴들이 하나씩 고개를 끄덕이고 떠난다. 마지막으로 {C}이(가) 검은 갓을 살짝 들어 보인다.")
t("endW_Sovereign", "The faces do not leave. They kneel. You find that you do not mind.", "那些面孔没有离开。它们跪下了。你发现自己并不在意。", "얼굴들은 떠나지 않는다. 무릎을 꿇는다. 당신은 그게 싫지 않다는 걸 깨닫는다.")
t("endW_Shifted", "You sleep well now. Somewhere, someone else does not.", "你现在睡得很好。某个地方，有人再也睡不好了。", "이제 당신은 잘 잔다. 어딘가의 누군가는 그렇지 못하다.")
t("end_W_Atoned", "Atoned", "赎清", "속죄")
t("end_W_Sovereign", "Demon Sovereign", "魔君", "마군")
t("end_W_Shifted", "The Debt Shifted", "转嫁之债", "떠넘긴 빚")
t("W_interest", "The collector came back for the interest of the shifted debt.", "讨债人回来收转嫁之债的利息了。", "빚 받는 자가 떠넘긴 빚의 이자를 받으러 돌아왔다.")

# ================================================================ X Mending the Bond (marriage)
t("name_X", "Mending the Bond", "破镜重圆", "깨진 인연 잇기")
t("task_X0", "{P} has left. Read what they left behind.", "{P}走了。看看对方留下了什么。", "{P}이(가) 떠났다. 남긴 것을 읽어라.")
t("task_X1", "Find {P} in {T} and stand before them (within 1 year).", "去{T}找到{P}，站到对方面前（一年内）。", "{T}에서 {P}을(를) 찾아 그 앞에 서라 (1년 안).")
t("task_X2", "Show {P} you have changed: three things (within 2 years).", "让{P}看到你变了：三件事（两年内）。", "{P}에게 변했음을 보여라: 세 가지 (2년 안).")
t("task_X3", "Wait for {P}'s answer.", "等待{P}的答复。", "{P}의 대답을 기다려라.")
t("X0_1", "The house is cold. On the table, under a cup, a letter in a hand you know.\n\"I waited longer than I should have. I've gone to {T}. Don't come unless you mean it.\"", "家里冷冰冰的。桌上，杯子底下压着一封信，是你认得的字迹。\n“我等得比该等的久了。我去{T}了。不是真心的话，就别来。”", "집이 차갑다. 탁자 위, 찻잔 아래에 아는 필체의 편지가 있다.\n\"기다려야 할 것보다 오래 기다렸어. {T}에 가 있을게. 진심이 아니면 오지 마.\"")
t("X0_1_o1", "Go after them", "去追", "뒤따라간다")
t("X0_1_o2", "Let them go", "放手", "보내 준다")
t("X1_wait", "You have not found {P} yet. {P} is in {T}.", "你还没找到{P}。{P}在{T}。", "아직 {P}을(를) 찾지 못했다. {P}은(는) {T}에 있다.")
t("X1_1", "You find {P} at the well, carrying water as if nothing were wrong.\n{P}: \"Oh. You actually came.\"", "你在井边找到了{P}，对方正提着水，像什么事都没发生。\n{P}：“哦。你居然真来了。”", "우물가에서 아무 일 없다는 듯 물을 긷는 {P}을(를) 찾는다.\n{P}: \"어. 진짜로 왔네.\"")
t("X1_o1", "\"I'm sorry. Truly.\"", "“对不起。真心的。”", "\"미안해. 진심으로.\"")
t("X1_o2", "Hold out a gift ({0} spirit stones)", "递上一份礼物（{0}灵石）", "선물을 내민다 (영석 {0})")
t("X1_o3", "\"Come home. Now.\"", "“回家。现在。”", "\"집에 가자. 지금.\"")
t("X1_soft", "{P} sets the bucket down, slowly.\n{P}: \"Words are cheap. Show me.\"", "{P}慢慢放下水桶。\n{P}：“话说得轻巧。做给我看。”", "{P}이(가) 물동이를 천천히 내려놓는다.\n{P}: \"말은 쉽지. 보여 줘.\"")
t("X1_hard", "{P} laughs without any warmth.\n{P}: \"Now? You haven't changed at all. If you want me back, show me.\"", "{P}笑了，一点温度都没有。\n{P}：“现在？你一点都没变。想让我回去，就做给我看。”", "{P}이(가) 온기 없이 웃는다.\n{P}: \"지금? 하나도 안 변했네. 날 다시 원하면, 보여 줘.\"")
t("X2_meal", "The first thing: a meal, cooked with your own hands, the way you never did.", "第一件事：亲手做一顿饭，你从来没做过的那种。", "첫째: 당신 손으로 지은 밥 한 끼. 한 번도 해 본 적 없는 방식으로.")
t("X2_meal_o1", "Cook it (3 herbs)", "下厨（3株草药）", "요리한다 (약초 3개)")
t("X2_meal_o2", "Cook it with whatever is in the kitchen", "用厨房里剩下的东西凑合做", "부엌에 있는 걸로 대충 만든다")
t("X2_meal_done", "It is not good. {P} eats all of it, and pretends not to smile.", "做得不好吃。{P}全吃完了，还假装没在笑。", "맛은 없다. {P}은(는) 다 먹고, 웃지 않는 척한다.")
t("X2_stay", "The second thing: a season at their side. No seclusion, no battles, no excuses.", "第二件事：陪在对方身边一季。不闭关，不打仗，不找借口。", "둘째: 한 계절 동안 곁에 머무는 것. 폐관도, 싸움도, 핑계도 없이.")
t("X2_stay_o1", "Stay", "留下", "머문다")
t("X2_stay_done", "Three months pass slowly, the good kind of slow. {P} starts leaving the door open in the evening.", "三个月过得很慢，是那种好的慢。{P}晚上开始不关门了。", "석 달이 천천히, 좋은 의미로 천천히 흐른다. {P}이(가) 저녁마다 문을 열어 두기 시작한다.")
t("X2_place", "The third thing: the place you first met. {P} wants to see if you remember it.", "第三件事：你们初次相遇的地方。{P}想看看你还记不记得。", "셋째: 처음 만난 곳. {P}은(는) 당신이 기억하는지 보고 싶어 한다.")
t("X2_place_o1", "\"Of course I remember.\"", "“我当然记得。”", "\"당연히 기억하지.\"")
t("X2_place_o2", "Admit you don't", "承认不记得", "기억 못 한다고 인정한다")
t("X2_place_yes", "You lead the way. You are wrong about the street, right about the tree. {P} laughs out loud for the first time in years.", "你领着路。街记错了，树记对了。{P}这些年来第一次放声大笑。", "당신이 앞장선다. 거리는 틀렸고, 나무는 맞았다. {P}이(가) 몇 년 만에 처음으로 소리 내어 웃는다.")
t("X2_place_no", "{P} sighs, then takes your hand and leads you there instead.\n{P}: \"Honest, at least.\"", "{P}叹了口气，然后牵起你的手，带你过去。\n{P}：“至少还算老实。”", "{P}이(가) 한숨 쉬고는 당신 손을 잡고 대신 데려간다.\n{P}: \"적어도 솔직하네.\"")
t("X3_1", "{P} stands in the doorway with a small bag, looking at you for a long time.", "{P}拎着一个小包袱站在门口，看了你很久。", "{P}이(가) 작은 보따리를 들고 문간에 서서 한참 당신을 본다.")
t("endX_Mended", "{P}: \"Fine. But if you disappear for three years again, I'm keeping the house.\"", "{P}：“好吧。但你要是再消失三年，房子归我。”", "{P}: \"좋아. 하지만 또 삼 년 사라지면, 집은 내 거야.\"")
t("endX_Parted", "{P}: \"I believe you've changed. I just don't love you anymore. I'm sorry.\"", "{P}：“我相信你变了。只是我已经不爱你了。对不起。”", "{P}: \"변한 건 믿어. 그냥 이제 사랑하지 않을 뿐이야. 미안해.\"")
t("endX_LetGo", "You fold the letter and put it away. Some doors are kinder left closed.", "你把信折好收起来。有些门，关着才是慈悲。", "편지를 접어 넣는다. 어떤 문은 닫아 두는 편이 다정하다.")
t("end_X_Mended", "Mended", "重归于好", "다시 이어짐")
t("end_X_Parted", "Parted", "各自天涯", "각자의 길")
t("end_X_LetGo", "Let Go", "放手", "놓아줌")

# race names (Myriad Races branches)
t("race_human", "Humans", "人族", "인족")
t("race_demon", "Demon Beasts", "妖族", "요족")
t("race_devil", "Devils", "魔族", "마족")
t("race_spirit", "Spirits", "灵族", "영족")
t("race_dragon", "Dragons", "龙族", "용족")
t("race_ghost", "Ghosts", "鬼族", "귀족")


# ================================================================ generation
if __name__ == "__main__":
    import glob, json, os, re
    import opencc
    cc = opencc.OpenCC("s2t")
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    conf = os.path.join(root, "3161035078", "ModProject", "ModConf")
    mine = lambda k: re.match(r"^story_(name_[TUVWX]|task_[TUVWX]\d|[TUVWX]\d|[TUVWX]_|end_[TUVWX]_|end[TUVWX]_|race_)", k) is not None

    def load(p):
        b = open(p, "rb").read()
        return json.loads(b.decode("utf-8-sig")), b.startswith(b"\xef\xbb\xbf"), b"\r\n" in b

    def starts(raw):
        """Offsets of the top-level objects of a JSON array text (braces outside strings)."""
        rs, depth, instr, esc = [], 0, False, False
        for i, ch in enumerate(raw):
            if instr:
                if esc: esc = False
                elif ch == "\\": esc = True
                elif ch == '"': instr = False
                continue
            if ch == '"': instr = True
            elif ch == "{":
                if depth == 0: rs.append(i)
                depth += 1
            elif ch == "}": depth -= 1
        return rs

    def save(p, d, bom, crlf, indent, old=None):
        """Writes the list. The text of the file before is kept up to its first entry changed or removed (its own
        formatting: a small diff); the entries from there on are written again (tab indented)."""
        if old is not None:
            j = 0
            while j < len(old) and j < len(d) and d[j] == old[j]: j += 1
            if j == len(old) == len(d): return
            raw = open(p, "rb").read().decode("utf-8-sig")
            nl = "\r\n" if crlf else "\n"
            body = ("," + nl).join("\t" + json.dumps(x, ensure_ascii=False, indent="\t").replace("\n", nl + "\t") for x in d[j:])
            if j < len(old):
                head = raw[:starts(raw)[j]].rstrip()
                head = head[:-1].rstrip() if head.endswith(",") else head   # the "," before the first entry rewritten
            else:
                head = raw[:raw.rstrip().rfind("]")].rstrip()
            sep = "" if head.endswith("[") else ","
            raw = head + (sep + nl + body if body else "") + nl + "]" + nl
            json.loads(raw)
            open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + raw.encode("utf-8"))
            return
        s = json.dumps(d, ensure_ascii=False, indent=indent) + "\n"
        if crlf: s = s.replace("\n", "\r\n")
        open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))

    keys = {"story_" + k: v for k, v in T.items()}
    keys.update({f"story_task_desc_{l}": ("{0}",) * 3 for l in LINES})
    p = os.path.join(conf, "story_localText.json")
    d, bom, crlf = load(p)
    import copy
    before = copy.deepcopy(d)
    # the ids of these lines: their own block (-1000022000.., docs/Taoist/02-Configs.md; the old block of the storylines
    # -1000007000.. runs into the next one)
    BLOCK = -1000022000
    inblock = [int(x["id"]) for x in d if BLOCK - 999 <= int(x["id"]) <= BLOCK]
    nid = (min(inblock) - 1) if inblock else BLOCK
    ids_str = isinstance(d[0]["id"], str)
    d = [x for x in d if not mine(x["key"]) or x["key"] in keys]
    have = {x["key"]: x for x in d}
    for k, (en, ch, kr) in keys.items():
        tc = cc.convert(ch)
        if k in have:
            have[k].update({"en": en, "ch": ch, "tc": tc, "kr": kr})
        else:
            d.append({"id": str(nid) if ids_str else nid, "key": k, "en": en, "ch": ch, "tc": tc, "kr": kr}); nid -= 1
    save(p, d, bom, crlf, 2, before)
    for f in glob.glob(os.path.join(conf, "*", "story_localText.json")):
        dd, b2, c2 = load(f)
        n0 = len(dd)
        dd = [x for x in dd if not mine(x["key"]) or x["key"] in keys]
        if len(dd) != n0: save(f, dd, b2, c2, "\t")

    # quests: StoryEvent.TaskId = 444447011 + the index of the line (A..S are 0..18, then T U V W X)
    p = os.path.join(conf, "story_taskBase.json")
    d, bom, crlf = load(p)
    before = copy.deepcopy(d)
    tmpl = next(x for x in d if x["id"] == "444447011")
    order = "ABCDEFGHIJKLMNOPQRSTUVWX"
    for l in LINES:
        tid = str(444447011 + order.index(l))
        e = dict(tmpl); e.update({"id": tid, "name": f"story_name_{l}", "desc": f"story_task_desc_{l}", "positionID": tmpl.get("positionID", "0")})
        if any(x["id"] == tid for x in d): d = [e if x["id"] == tid else x for x in d]
        else: d.append(e)
    save(p, d, bom, crlf, "\t", before)
    # the progress of a quest of type 104 (the game's CreateTask throws without it): requireNumber = the acts of the line
    ACTS = {"T": 5, "U": 5, "V": 5, "W": 5, "X": 4}
    p = os.path.join(conf, "story_task104.json")
    d, bom, crlf = load(p)
    before = copy.deepcopy(d)
    for l in LINES:
        tid = str(444447011 + order.index(l))
        e = {"id": tid, "requireNumber": str(ACTS[l])}
        if any(x["id"] == tid for x in d): d = [e if x["id"] == tid else x for x in d]
        else: d.append(e)
    save(p, d, bom, crlf, "\t", before)

    # docs
    for l, (fname, title, note) in LINES.items():
        M = [f"# Line {l} — \"{title}\" ({note})", "",
             "Dialogue of the line (6.6.2; generated by `scripts/content/storylines-late.py` with its texts: edit the script, not this page).",
             "Design: `../06-Storylines-Draft.md` section 8; conventions: `00-Conventions.md`. Code: "
             f"`ModMain/Story/Lines/Line{l}_*.cs`.", ""]
        for k, (en, ch, kr) in T.items():
            if re.match(rf"^(name_|task_){l}\b|^(name_|task_){l}\d|^{l}\d|^{l}_|^end_{l}_|^end{l}_", k):
                M.append(f"- `{k}`: " + en.replace("\n", " / "))
        open(os.path.join(root, "docs", "Taoist", "Storylines", fname), "w", encoding="utf-8", newline="\n").write("\n".join(M) + "\n")
    print(f"{len(T)} texts, {len(LINES)} lines")
