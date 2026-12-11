# Scenes of married life (6.6.2): nodes. Text keys family_life_<node>, options family_life_<node>_o<i>.
# A node: t = (en, ch, kr); o = options [(texts, {next, cost, nomoney, explain, fail, preg})]; an end node: e = effects
# {intim, mood, life, exp, rival, night}. {0} companion, {1} rival, {2} exp; options: {0} the stones of the scene.
START = {"Meal": "meal", "Quarrel": "quarrel", "Jealousy": "jealous", "Illness": "ill", "Anniversary": "anniv",
         "DualCultivation": "dual", "Stars": "stars", "Cravings": "crave"}

N = {}
def node(i, en, ch, kr, opts=None, **e):
    N[i] = {"t": (en, ch, kr), "o": opts or [], "e": e}
def o(en, ch, kr, nxt, **k):
    d = {"next": nxt}; d.update(k); return ((en, ch, kr), d)

# ---------------------------------------------------------------- meal
node("meal",
 "{0} sets a steaming pot on the table and wipes their hands on a sleeve. \"Spirit-herb stew! Well... the herbs were spirit herbs. What happened after is between me and the stove.\"",
 "{0}把一锅热气腾腾的东西端上桌，在袖子上擦了擦手。“灵草炖汤！嗯……下锅前确实是灵草。之后发生了什么，那是我和灶台之间的事。”",
 "{0}이(가) 김이 펄펄 나는 냄비를 식탁에 올리고 소매에 손을 닦는다. \"영초 탕이야! 음... 넣을 땐 분명 영초였어. 그 뒤 일은 나랑 아궁이 사이의 비밀이고.\"",
 [o("Taste it bravely", "勇敢地尝一口", "용감하게 맛본다", "meal_taste"),
  o("\"Why is the stove smoking?\"", "“灶台怎么在冒烟？”", "\"아궁이에서 왜 연기가 나?\"", "meal_smoke"),
  o("\"I already ate at the inn.\"", "“我在客栈吃过了。”", "\"객잔에서 먹고 왔는데.\"", "meal_end_inn")])
node("meal_taste",
 "It is... crunchy. Stew should not be crunchy. {0} watches you chew with shining, hopeful eyes.",
 "嗯……嘎嘣脆。炖汤不该是脆的。{0}眼睛亮晶晶地盯着你嚼。",
 "음... 바삭하다. 탕이 바삭하면 안 되는데. {0}이(가) 반짝이는 눈으로 당신이 씹는 걸 지켜본다.",
 [o("\"Delicious! Tastes like home.\"", "“好吃！有家的味道。”", "\"맛있어! 집 맛이 나.\"", "meal_end_home"),
  o("\"Honestly? It's... interesting.\"", "“说实话？挺……特别的。”", "\"솔직히? 음... 독특해.\"", "meal_honest")])
node("meal_honest",
 "{0} narrows their eyes. \"Interesting. Like a poison you have never met before?\"",
 "{0}眯起眼睛：“特别？像一种你从没见过的毒药那种特别？”",
 "{0}이(가) 눈을 가늘게 뜬다. \"독특해? 처음 보는 독약 같은 독특함?\"",
 [o("\"Like a treasure I've never met before!\"", "“像一件从没见过的宝贝！”", "\"처음 보는 보물 같은 독특함!\"", "meal_end_treasure"),
  o("\"...Like a poison, yes.\"", "“……像毒药，没错。”", "\"...독약 같은 거, 맞아.\"", "meal_end_poison")])
node("meal_smoke",
 "{0} spins around. \"The rice!\" Together you rescue what can be rescued: half a pot of rice and most of your eyebrows.",
 "{0}猛地转身：“饭！”你们一起抢救能抢救的：半锅米饭，和你大半条眉毛。",
 "{0}이(가) 휙 돌아선다. \"밥!\" 둘이서 건질 수 있는 걸 건졌다. 밥 반 솥, 그리고 당신 눈썹 대부분.",
 [o("Laugh and cook together", "笑着一起重新做", "웃으며 함께 다시 만든다", "meal_end_together"),
  o("Buy noodles from the inn", "去客栈买面", "객잔에서 국수를 사 온다", "meal_end_noodles")])
node("meal_end_inn",
 "{0} stares at you. Then at the pot. Then at you. \"The inn.\" You eat a second dinner, in complete silence.",
 "{0}盯着你，又盯着锅，再盯着你。“客栈。”你默默地吃了第二顿晚饭，一句话都没敢说。",
 "{0}이(가) 당신을 보고, 냄비를 보고, 다시 당신을 본다. \"객잔.\" 당신은 완벽한 침묵 속에서 두 번째 저녁을 먹었다.",
 intim=-10)
node("meal_end_home",
 "{0} beams so brightly you almost forget the crunch. \"Then I'll make it every day!\" You fear for your teeth, and smile anyway.",
 "{0}笑得灿烂极了，你差点忘了那股脆劲。“那我天天给你做！”你替自己的牙担心了一下，还是笑了。",
 "{0}이(가) 너무 환하게 웃어서 바삭함도 잊을 뻔했다. \"그럼 매일 해 줄게!\" 이가 걱정되지만, 그래도 웃는다.",
 intim=15, mood=10)
node("meal_end_treasure",
 "{0} snorts with laughter. \"Smooth talker. Eat, then, treasure hunter.\" You finish the bowl. Every crunchy bit.",
 "{0}噗嗤笑出声：“油嘴滑舌。那就吃吧，寻宝人。”你把一碗吃得干干净净，每一口脆的都没放过。",
 "{0}이(가) 푸흡 웃는다. \"말은 잘해. 그럼 먹어, 보물 사냥꾼.\" 당신은 한 그릇을 비웠다. 바삭한 것까지 전부.",
 intim=10, mood=5)
node("meal_end_poison",
 "Silence. Then {0} tastes it, chokes, and bursts out laughing. \"Heavens, it IS poison!\" Dinner is bread and laughter.",
 "一阵沉默。{0}自己尝了一口，呛住了，然后大笑起来：“天哪，还真是毒药！”晚饭就是馒头和笑声。",
 "침묵. {0}이(가) 직접 맛보더니 사레들리고, 웃음을 터뜨린다. \"세상에, 진짜 독약이네!\" 저녁은 빵과 웃음이었다.",
 intim=5, mood=10)
node("meal_end_together",
 "You cook side by side, elbows bumping, flour everywhere. The meal is late, simple, and the best you have had in months.",
 "你们并肩做饭，胳膊肘撞来撞去，面粉撒得到处都是。饭菜晚了、简单了，却是你几个月来吃过最好的一顿。",
 "팔꿈치를 부딪치며 나란히 요리하니 밀가루가 사방에 날린다. 늦고 소박했지만, 몇 달 만에 가장 맛있는 식사였다.",
 intim=15, mood=10)
node("meal_end_noodles",
 "You eat inn noodles on the doorstep. {0} steals the egg from your bowl without a word. Fair enough.",
 "你们坐在门槛上吃客栈的面。{0}一声不吭地夹走了你碗里的蛋。算了，应该的。",
 "문턱에 앉아 객잔 국수를 먹는다. {0}이(가) 말없이 당신 그릇의 계란을 가져간다. 그럴 만하지.",
 intim=5)

# ---------------------------------------------------------------- quarrel
node("quarrel",
 "{0} is sweeping the yard very loudly. Very, very loudly. When you say hello, the broom answers for them.",
 "{0}在院子里扫地，扫得很响。非常、非常响。你打招呼，回答你的是扫帚。",
 "{0}이(가) 마당을 아주 시끄럽게 쓸고 있다. 아주, 아주 시끄럽게. 인사를 건네자 빗자루가 대신 대답한다.",
 [o("\"Did I... do something?\"", "“我……做错什么了吗？”", "\"내가... 뭐 잘못했어?\"", "quarrel_what"),
  o("Slip into the cultivation room", "溜进修炼室", "수련실로 슬쩍 숨는다", "quarrel_hide")])
node("quarrel_what",
 "\"Do something? You did NOTHING. Three months. Not one letter. I talked to the chickens more than to you.\"",
 "“做错？你什么都没做！三个月，一封信都没有。我跟鸡说的话都比跟你多。”",
 "\"잘못? 아무것도 안 했지! 석 달 동안 편지 한 장 없었어. 닭이랑 한 얘기가 너랑 한 얘기보다 많아.\"",
 [o("Apologize sincerely", "真诚地道歉", "진심으로 사과한다", "quarrel_sorry"),
  o("\"The chickens are good listeners, though.\"", "“不过鸡确实很会听人说话。”", "\"그래도 닭들은 잘 들어 주잖아.\"", "quarrel_chickens"),
  o("Pull out a gift ({0} spirit stones)", "掏出一份礼物（{0}灵石）", "선물을 꺼낸다 (영석 {0})", "quarrel_end_gift", cost=True, nomoney="quarrel_end_empty")])
node("quarrel_hide",
 "A moment later the door slides open. {0} sets down a cup of tea, says \"Enjoy your SOLITUDE\", and slides it shut. The tea is cold. On purpose.",
 "没过多久，门被拉开。{0}放下一杯茶，说了句“好好享受你的清修”，又把门拉上。茶是凉的。故意的。",
 "잠시 후 문이 열린다. {0}이(가) 차 한 잔을 내려놓고 \"고독을 즐기시길\" 하더니 문을 닫는다. 차는 식어 있다. 일부러.",
 [o("Go out and apologize", "出去道歉", "나가서 사과한다", "quarrel_sorry"),
  o("Drink the cold tea and keep cultivating", "喝了凉茶继续修炼", "식은 차를 마시고 계속 수련한다", "quarrel_end_cold")])
node("quarrel_sorry",
 "You gently take the broom from {0}'s hands. \"I'm sorry. I should have written. I missed you every day.\" {0} sniffs. \"...Every day?\"",
 "你轻轻接过扫帚：“对不起，我该写信的。我每天都想你。”{0}吸了吸鼻子：“……每天？”",
 "빗자루를 살며시 받아 든다. \"미안해. 편지했어야 했는데. 매일 보고 싶었어.\" {0}이(가) 코를 훌쩍인다. \"...매일?\"",
 [o("\"Every single day.\"", "“每一天。”", "\"하루도 빠짐없이.\"", "quarrel_end_everyday"),
  o("\"Well... most days.\"", "“嗯……大部分日子。”", "\"음... 거의 매일.\"", "quarrel_end_most")])
node("quarrel_chickens",
 "{0} stares at you. Then the broom hits you, gently but very precisely, three times.",
 "{0}盯着你看了半晌。然后扫帚落在你身上，轻轻的，但非常精准，一共三下。",
 "{0}이(가) 당신을 빤히 본다. 그리고 빗자루가 당신을 때린다. 살살, 하지만 아주 정확하게, 세 번.",
 [o("Surrender and hug {0}", "投降，抱住对方", "항복하고 끌어안는다", "quarrel_end_hug"),
  o("Run", "跑", "도망친다", "quarrel_end_run")])
node("quarrel_end_gift",
 "{0} takes the gift with a loud \"hmph\". Then turns it over twice, and a smile slips out despite every effort.",
 "{0}重重地“哼”了一声接过礼物，翻来覆去看了两遍，嘴角还是没忍住翘了起来。",
 "{0}이(가) 크게 \"흥\" 하며 선물을 받는다. 두어 번 뒤집어 보더니, 아무리 참아도 미소가 새어 나온다.",
 intim=20)
node("quarrel_end_empty",
 "You reach into your pouch with great confidence. It is empty. {0} watches your hand come out with nothing, and sweeps even louder.",
 "你信心满满地把手伸进钱袋。空的。{0}看着你空手而出，扫得更响了。",
 "자신 있게 주머니에 손을 넣었다. 텅 비었다. 빈손이 나오는 걸 본 {0}이(가) 더 시끄럽게 쓸기 시작한다.",
 intim=-10)
node("quarrel_end_cold",
 "You cultivate. The tea is cold. Dinner is cold. The bed, tonight, is also cold.",
 "你继续修炼。茶是凉的，晚饭是凉的，今晚的被窝，也是凉的。",
 "당신은 수련을 계속했다. 차도 식었고, 저녁도 식었고, 오늘 밤 이불도 차갑다.",
 intim=-20)
node("quarrel_end_everyday",
 "{0} hits your chest, not very hard, then leans into it. \"Next time, write. Even one line. Even 'still alive'.\"",
 "{0}捶了你胸口一下，不太用力，然后靠了上来：“下次记得写信。哪怕一行字，哪怕只写‘还活着’。”",
 "{0}이(가) 당신 가슴을 콩 치더니 기대 온다. \"다음엔 편지해. 한 줄이라도. '아직 살아 있음'이라도.\"",
 intim=20)
node("quarrel_end_most",
 "{0} groans and laughs at the same time. \"Most days. Wonderful. I'll take it, you idiot.\"",
 "{0}又是叹气又是笑：“大部分日子。真好。行吧，我认了，傻瓜。”",
 "{0}이(가) 한숨과 웃음을 동시에 터뜨린다. \"거의 매일. 훌륭하네. 그걸로 봐줄게, 바보야.\"",
 intim=10, mood=5)
node("quarrel_end_hug",
 "You hug a person and a broom at the same time. After a while, only the broom is still angry.",
 "你连人带扫帚一起抱住。过了一会儿，还在生气的就只剩扫帚了。",
 "사람과 빗자루를 한꺼번에 끌어안았다. 잠시 후, 아직 화난 건 빗자루뿐이다.",
 intim=10)
node("quarrel_end_run",
 "You run. {0} chases you twice around the yard. The neighbours applaud. You sleep in the woodshed.",
 "你跑了。{0}追着你绕院子跑了两圈，邻居们拍手叫好。你今晚睡柴房。",
 "도망쳤다. {0}이(가) 마당을 두 바퀴 쫓아온다. 이웃들이 박수를 친다. 오늘 밤은 장작 창고에서 잔다.",
 intim=-15, mood=5)

# ---------------------------------------------------------------- jealousy
node("jealous",
 "{0} is polishing a sword. {0} does not use a sword. \"So,\" comes the question, without a glance up, \"who is {1}?\"",
 "{0}在擦一把剑。{0}根本不用剑。“所以，”头也不抬地问，“{1}是谁？”",
 "{0}이(가) 검을 닦고 있다. {0}은(는) 검을 쓰지 않는다. \"그래서,\" 고개도 들지 않고 묻는다. \"{1}은(는) 누구야?\"",
 [o("\"A friend. Just a friend.\"", "“朋友，只是朋友。”", "\"친구야. 그냥 친구.\"", "jealous_friend"),
  o("\"Are you... jealous?\"", "“你……吃醋了？”", "\"너... 질투해?\"", "jealous_jealous"),
  o("\"None of your business.\"", "“不关你的事。”", "\"네가 상관할 일 아니야.\"", "jealous_end_cold")])
node("jealous_friend",
 "\"A friend.\" The polishing gets faster. \"A friend you laugh with at the teahouse. I heard. Everyone heard.\"",
 "“朋友。”擦剑的速度更快了。“一个陪你在茶楼说说笑笑的朋友。我听说了。大家都听说了。”",
 "\"친구.\" 검 닦는 손이 빨라진다. \"찻집에서 같이 깔깔대는 친구. 들었어. 다들 들었지.\"",
 [o("Explain everything honestly", "一五一十地解释", "전부 솔직하게 설명한다", "jealous_end_trust", explain=True, fail="jealous_end_doubt"),
  o("Swear to keep away from {1}", "发誓远离对方", "그 사람을 멀리하겠다고 맹세한다", "jealous_end_swear")])
node("jealous_jealous",
 "\"Jealous? Me?\" The sword squeaks. \"I am a cultivator of a calm heart.\" The sword squeaks again, louder.",
 "“吃醋？我？”剑被擦得吱吱作响。“我可是道心平和的修士。”剑又吱了一声，更响了。",
 "\"질투? 내가?\" 검이 끽 소리를 낸다. \"나는 마음이 고요한 수사야.\" 검이 더 크게 끽 소리를 낸다.",
 [o("\"You're cute when you're jealous.\"", "“你吃醋的样子真可爱。”", "\"질투하는 모습 귀엽네.\"", "jealous_end_cute"),
  o("Explain honestly", "老实解释", "솔직하게 설명한다", "jealous_end_trust", explain=True, fail="jealous_end_doubt")])
node("jealous_end_trust",
 "{0} listens to the end, puts the sword down, and sighs. \"Fine. I believe you. But next time you go to the teahouse, I'm coming too.\"",
 "{0}听你说完，放下剑，叹了口气：“好吧，我信你。不过下次去茶楼，我也要去。”",
 "{0}이(가) 끝까지 듣고 검을 내려놓으며 한숨 쉰다. \"알았어, 믿을게. 근데 다음에 찻집 갈 땐 나도 갈 거야.\"",
 intim=10)
node("jealous_end_doubt",
 "{0} doesn't believe a word. The sword gets polished all night. You can hear it from the bedroom.",
 "{0}一个字也不信。那把剑被擦了一整夜，你在卧房里都听得见。",
 "{0}은(는) 한마디도 믿지 않는다. 검은 밤새 닦였다. 침실에서도 그 소리가 들린다.",
 intim=-20)
node("jealous_end_swear",
 "You swear to keep away from {1}. {0} puts the sword down and clings to your arm all evening. {1} will hear of it, and will not be pleased.",
 "你发誓远离{1}。{0}放下剑，整晚都挽着你的胳膊。{1}听说后，自然心中不快。",
 "{1}을(를) 멀리하겠다고 맹세했다. {0}이(가) 검을 내려놓고 저녁 내내 당신 팔에 매달린다. {1}은(는) 이 소식에 언짢아할 것이다.",
 intim=25, rival=True)
node("jealous_end_cute",
 "{0} turns red to the ears and threatens you with the sword. It is the cutest threat you have ever received.",
 "{0}从脸红到耳根，拿剑指着你威胁。这是你这辈子收到过最可爱的威胁。",
 "{0}이(가) 귀까지 빨개져서 검으로 당신을 위협한다. 살면서 받아 본 가장 귀여운 협박이다.",
 intim=15, mood=10)
node("jealous_end_cold",
 "{0}'s eyes redden. \"Then I am none of yours either.\" The door closes softly. That is worse than a slam.",
 "{0}红了眼眶：“那我的事，也不用你管。”门被轻轻关上。这比摔门更可怕。",
 "{0}의 눈시울이 붉어진다. \"그럼 내 일도 상관하지 마.\" 문이 조용히 닫힌다. 쾅 닫는 것보다 더 무섭다.",
 intim=-30)

# ---------------------------------------------------------------- illness
node("ill",
 "{0} sneezes, and a tiny bolt of lightning shoots out of their nose. A qi backlash: fever, chills and, apparently, sparks.",
 "{0}打了个喷嚏，鼻子里蹦出一道小闪电。真气反噬：发烧、发冷，看样子还会冒火花。",
 "{0}이(가) 재채기를 하자 코에서 작은 번개가 튀어나온다. 진기 역류다. 열, 오한, 그리고 보아하니 불꽃까지.",
 [o("Put {0} to bed and stay", "扶上床，守在身边", "눕히고 곁을 지킨다", "ill_bed"),
  o("Buy the best medicine ({0} spirit stones)", "买最好的药（{0}灵石）", "가장 좋은 약을 산다 (영석 {0})", "ill_end_medicine", cost=True, nomoney="ill_end_nomoney"),
  o("\"You'll be fine, I have to cultivate.\"", "“你会好的，我得去修炼。”", "\"괜찮을 거야, 난 수련해야 해.\"", "ill_end_alone")])
node("ill_bed",
 "\"I'm fine,\" says {0}, from under three blankets. \"Go cultivate.\" Then, quieter: \"...Stay a little?\"",
 "“我没事，”{0}从三层被子底下说，“去修炼吧。”然后小声补了一句：“……再陪我一会儿？”",
 "\"나 괜찮아.\" 이불 세 겹 아래에서 {0}이(가) 말한다. \"가서 수련해.\" 그리고 작게. \"...조금만 더 있어 줄래?\"",
 [o("Make congee for {0}", "给对方熬粥", "죽을 쑤어 준다", "ill_congee"),
  o("Tell the story of how you met", "讲你们相遇的故事", "처음 만난 이야기를 들려준다", "ill_end_story")])
node("ill_congee",
 "Your congee is... thick. Very thick. The spoon stands up on its own. {0} looks at it with deep respect.",
 "你熬的粥……很稠。非常稠。勺子自己就能立起来。{0}怀着深深的敬意看着它。",
 "당신이 쑨 죽은... 되다. 아주 되다. 숟가락이 혼자 선다. {0}이(가) 경외심 어린 눈으로 바라본다.",
 [o("\"It's medicinal thickness.\"", "“这叫药用浓稠度。”", "\"이건 약효를 위한 농도야.\"", "ill_end_thick"),
  o("Feed them spoon by spoon", "一勺一勺地喂", "한 숟가락씩 떠먹여 준다", "ill_end_feed")])
node("ill_end_medicine",
 "The medicine works fast. By evening {0} is sitting up, sparkless, and complaining that you overpaid. You did.",
 "药效很快。到了傍晚，{0}已经能坐起来，不冒火花了，还抱怨你买贵了。确实买贵了。",
 "약효가 빠르다. 저녁이 되자 {0}은(는) 일어나 앉았고, 불꽃도 멎었고, 너무 비싸게 샀다고 투덜댄다. 맞는 말이다.",
 intim=10)
node("ill_end_nomoney",
 "The apothecary laughs at your purse. You come back with a bag of free herbs and a lecture. {0} recovers slowly, a little hurt.",
 "药铺掌柜看着你的钱袋笑了。你带回一包白送的草药和一顿说教。{0}慢慢好了，心里有点委屈。",
 "약방 주인이 당신 주머니를 보고 웃는다. 공짜 약초 한 봉지와 잔소리를 들고 돌아왔다. {0}은(는) 천천히 나았지만, 조금 서운하다.",
 intim=-5)
node("ill_end_alone",
 "{0} recovers alone. The illness took a year of life, and some warmth from the way {0} looks at you.",
 "{0}独自熬了过来。这场病折了一年寿元，也让{0}看你时，眼里少了几分温度。",
 "{0}은(는) 홀로 이겨냈다. 병은 수명 1년을 앗아 갔고, 당신을 보는 눈빛에서 온기도 조금 앗아 갔다.",
 intim=-20, life=-12)
node("ill_end_story",
 "You tell how you met: badly, with sound effects. {0} corrects every detail and falls asleep smiling in the middle of the third correction.",
 "你讲你们怎么相遇的：讲得乱七八糟，还配了音效。{0}每个细节都要纠正，纠正到第三处时，带着笑睡着了。",
 "처음 만난 이야기를 해 준다. 엉망진창으로, 효과음까지 넣어서. {0}은(는) 사사건건 바로잡다가, 세 번째 정정 도중 웃으며 잠든다.",
 intim=20)
node("ill_end_thick",
 "{0} laughs until they cough, eats every bite, and the fever breaks the next morning. Medicinal thickness, indeed.",
 "{0}笑到咳嗽，却一口不剩地吃完了。第二天早上烧就退了。药用浓稠度，果然有用。",
 "{0}은(는) 기침이 날 때까지 웃고는 한 숟갈도 남기지 않았다. 다음 날 아침 열이 내렸다. 약효 농도, 과연.",
 intim=20, mood=5)
node("ill_end_feed",
 "You blow on every spoonful. {0} pretends to complain and opens their mouth every single time. The fever breaks the next morning.",
 "你每一勺都吹凉了才喂。{0}嘴上嫌弃，却每一次都乖乖张嘴。第二天早上烧就退了。",
 "숟가락마다 후후 불어 준다. {0}은(는) 투덜대는 척하면서도 매번 입을 벌린다. 다음 날 아침 열이 내렸다.",
 intim=25)

# ---------------------------------------------------------------- anniversary
node("anniv",
 "You come home to candles everywhere and {0} in their best robes. \"Do you know what day it is?\" There is danger in that smile.",
 "你一回家，满屋都是蜡烛，{0}穿着最好看的衣裳。“知道今天是什么日子吗？”那个笑容里藏着杀气。",
 "집에 오니 사방에 촛불이고, {0}이(가) 가장 좋은 옷을 입고 있다. \"오늘이 무슨 날인지 알아?\" 그 미소에 살기가 서려 있다.",
 [o("\"Of course! Our anniversary.\"", "“当然！我们的纪念日。”", "\"당연하지! 우리 기념일.\"", "anniv_yes"),
  o("\"...Tuesday?\"", "“……星期二？”", "\"...화요일?\"", "anniv_tuesday")])
node("anniv_yes",
 "{0}'s smile becomes a real one. \"Right answer. And? Where is my present?\"",
 "{0}的笑容变得真心起来：“答对了。然后呢？我的礼物呢？”",
 "{0}의 미소가 진짜 미소로 바뀐다. \"정답. 그래서? 내 선물은?\"",
 [o("A feast in town ({0} spirit stones)", "去城里摆一桌（{0}灵石）", "마을에서 잔치 (영석 {0})", "anniv_end_feast", cost=True, nomoney="anniv_end_stroll"),
  o("A flower picked on the way home", "回家路上摘的一朵花", "오는 길에 꺾은 꽃 한 송이", "anniv_end_flower"),
  o("\"I am the present.\"", "“我就是礼物。”", "\"내가 선물이야.\"", "anniv_end_me")])
node("anniv_tuesday",
 "The candles flicker. {0}'s eye twitches. \"Tuesday.\"",
 "烛火摇曳。{0}的眼角抽了一下：“星期二。”",
 "촛불이 흔들린다. {0}의 눈가가 꿈틀한다. \"화요일.\"",
 [o("\"...Tuesday, our anniversary! Got you!\"", "“……星期二，我们的纪念日！骗到你了吧！”", "\"...화요일, 우리 기념일! 속았지!\"", "anniv_end_save"),
  o("Kneel and beg forgiveness", "跪下求饶", "무릎 꿇고 용서를 빈다", "anniv_end_kneel")])
node("anniv_end_feast",
 "A feast, lanterns, a musician who only knows two songs. {0} sings along to both, badly, and will remember this night for years.",
 "酒席、花灯，还有一个只会两首曲子的乐师。{0}跟着两首都唱了，唱得很难听，但这一夜会记很多年。",
 "잔치, 등불, 그리고 노래를 두 곡밖에 모르는 악사. {0}은(는) 두 곡 다 엉망으로 따라 불렀고, 이 밤을 오래도록 기억할 것이다.",
 intim=25, mood=15)
node("anniv_end_stroll",
 "Your purse disagrees with the feast. You stroll the lantern-lit streets instead, sharing one roasted sweet potato. {0} says it is better than a feast. Almost.",
 "钱袋不同意摆酒席。你们改成在花灯下散步，分吃一个烤红薯。{0}说这比酒席还好。差不多吧。",
 "주머니가 잔치에 반대한다. 대신 등불 거리를 걸으며 군고구마 하나를 나눠 먹었다. {0}은(는) 잔치보다 낫다고 한다. 거의.",
 intim=10, mood=5)
node("anniv_end_flower",
 "It is a slightly squashed flower. {0} tucks it behind their ear anyway and refuses to take it off for the rest of the night.",
 "那朵花有点被压扁了。{0}还是把它别在耳后，一整晚都不肯摘下来。",
 "조금 찌그러진 꽃이다. 그래도 {0}은(는) 귀 뒤에 꽂고 밤새 빼지 않는다.",
 intim=10)
node("anniv_end_me",
 "{0} looks you up and down, very slowly. \"...Acceptable. Barely.\" Then {0} pulls you in by the collar.",
 "{0}慢慢地把你从头打量到脚：“……勉强可以接受。”然后揪着你的衣领把你拉了过去。",
 "{0}이(가) 당신을 아주 천천히 위아래로 훑어본다. \"...봐줄 만하네. 겨우.\" 그리고 멱살을 잡아 끌어당긴다.",
 intim=15, mood=10)
node("anniv_end_save",
 "{0} almost believes you. Almost. \"Nice save. You're still sleeping on the cold side of the bed.\"",
 "{0}差点就信了。差一点。“救得不错。不过你今晚还是睡床的冷边。”",
 "{0}은(는) 거의 믿을 뻔했다. 거의. \"잘 수습했네. 그래도 오늘은 침대 차가운 쪽에서 자.\"",
 intim=0, mood=5)
node("anniv_end_kneel",
 "You kneel. {0} blows out the candles one by one, slowly, staring at you. Next year you will remember. You will remember forever.",
 "你跪下了。{0}盯着你，一根一根地、慢慢地吹灭蜡烛。明年你一定会记得。你会记一辈子。",
 "무릎을 꿇었다. {0}이(가) 당신을 노려보며 촛불을 하나씩, 천천히 끈다. 내년엔 기억할 것이다. 평생 기억할 것이다.",
 intim=-20)

# ---------------------------------------------------------------- dual cultivation
node("dual",
 "{0} sits cross-legged on the bed and pats the spot in front of them. \"Dual cultivation tonight. Qi only! ...Mostly qi.\"",
 "{0}盘腿坐在床上，拍了拍面前的位置：“今晚双修。只修真气！……大部分是真气。”",
 "{0}이(가) 침대에 가부좌를 틀고 앞자리를 톡톡 두드린다. \"오늘 밤은 쌍수야. 기만! ...대부분은 기만.\"",
 [o("Sit down", "坐过去", "마주 앉는다", "dual_sit"),
  o("Decline politely", "婉言谢绝", "정중히 거절한다", "dual_end_no")])
node("dual_sit",
 "Palm to palm, your qi meets that of {0}, warm and steady. Then, in the deepest silence of the meditation, {0}'s stomach growls.",
 "掌心相对，你的真气与对方相融，温暖而平稳。然后，在入定最深的寂静里，{0}的肚子咕噜叫了一声。",
 "손바닥을 맞대자 기와 기가 만난다. 따뜻하고 고요하다. 그런데 명상의 가장 깊은 정적 속에서, {0}의 배가 꼬르륵 운다.",
 [o("Stay focused", "保持专注", "집중을 유지한다", "dual_end_focus"),
  o("Burst out laughing", "笑出声来", "웃음을 터뜨린다", "dual_end_laugh")])
node("dual_end_no",
 "{0} sighs dramatically and falls back onto the pillows. \"Fine. I'll cultivate with the cat.\"",
 "{0}夸张地叹了口气，往枕头上一倒：“行吧。我跟猫双修去。”",
 "{0}이(가) 과장되게 한숨을 쉬며 베개에 벌러덩 눕는다. \"알았어. 고양이랑 수련할래.\"",
 intim=-5)
node("dual_end_focus",
 "You hold back the laughter and guide the qi until dawn. You gain {2} exp; {0} grows stronger too. Both of you are exhausted, and both of you are smiling.",
 "你憋住笑，引导真气直到天明。你获得{2}修为，{0}也有所精进。两个人都累坏了，也都在笑。",
 "웃음을 참고 새벽까지 기를 이끌었다. 수위 {2}을(를) 얻었고 {0}도 강해졌다. 둘 다 녹초가 됐고, 둘 다 웃고 있다.",
 intim=10, exp=True)
node("dual_end_laugh",
 "The qi scatters as you both collapse laughing. You start over three times. By dawn you have gained {2} exp anyway, and a case of hiccups each.",
 "真气一下子散了，你们笑倒在床上。重来了三次。到天亮，你还是获得了{2}修为，外加两人各一场打嗝。",
 "기가 흩어지고 둘이 웃다 쓰러진다. 세 번을 다시 시작했다. 새벽까지 그래도 수위 {2}을(를) 얻었고, 딸꾹질도 하나씩 얻었다.",
 intim=15, mood=10, exp=True)

# ---------------------------------------------------------------- stars
node("stars",
 "{0} drags you up onto the roof with a blanket and two cups of wine. \"Look, the stars are out. Be romantic.\"",
 "{0}抱着毯子、端着两杯酒，硬把你拉上屋顶：“看，星星出来了。浪漫一点。”",
 "{0}이(가) 담요와 술 두 잔을 들고 당신을 지붕 위로 끌고 간다. \"봐, 별이 떴어. 로맨틱하게 굴어 봐.\"",
 [o("Name a star after {0}", "用对方的名字给星星命名", "별에 그 이름을 붙여 준다", "stars_name"),
  o("Point out that the roof is leaking", "指出屋顶在漏水", "지붕이 샌다고 말한다", "stars_roof"),
  o("Go back to cultivate", "回去修炼", "수련하러 돌아간다", "stars_end_leave")])
node("stars_name",
 "\"That one,\" you say, pointing. \"I name it after you.\" {0} squints. \"That's a lantern on the next roof.\"",
 "“那一颗，”你指着说，“我用你的名字给它命名。”{0}眯眼一看：“那是隔壁屋顶上的灯笼。”",
 "\"저 별,\" 당신이 가리킨다. \"네 이름을 붙여 줄게.\" {0}이(가) 눈을 가늘게 뜬다. \"저건 옆집 지붕의 등불인데.\"",
 [o("\"A very bright lantern. Like you.\"", "“一盏很亮的灯笼。就像你。”", "\"아주 밝은 등불이지. 너처럼.\"", "stars_end_lantern"),
  o("Kiss {0} instead of answering", "不回答，直接亲上去", "대답 대신 입을 맞춘다", "stars_end_night", preg="stars_end_kiss")])
node("stars_roof",
 "{0} looks at you for a long time. \"I bring you wine under the stars, and you talk about the roof.\"",
 "{0}看了你很久：“我在星空下给你端酒，你跟我聊屋顶。”",
 "{0}이(가) 한참 당신을 바라본다. \"별빛 아래서 술을 가져왔더니, 지붕 얘기를 하네.\"",
 [o("\"...I'll fix it tomorrow. For us.\"", "“……我明天就修。为了我们。”", "\"...내일 고칠게. 우리를 위해서.\"", "stars_end_tomorrow"),
  o("Fix the roof right now", "现在就修", "지금 당장 고친다", "stars_end_fix")])
node("stars_end_leave",
 "{0} stays on the roof alone a while longer, drinking both cups of wine. The stars don't mind. {0} does.",
 "{0}一个人在屋顶上又坐了好一会儿，把两杯酒都喝了。星星不在意。{0}在意。",
 "{0}은(는) 혼자 지붕에 한참 더 앉아 술 두 잔을 다 마셨다. 별들은 신경 쓰지 않는다. {0}은(는) 신경 쓴다.",
 intim=-5)
node("stars_end_lantern",
 "{0} laughs and pulls the blanket over both of you. You name every lantern in town after {0}, one by one, until dawn.",
 "{0}笑着把毯子盖在你们俩身上。你把城里每一盏灯笼都用对方的名字命名了一遍，一直到天亮。",
 "{0}이(가) 웃으며 담요를 둘에게 덮는다. 당신은 마을의 등불마다 그 이름을 하나씩 붙여 주다 보니 새벽이 됐다.",
 intim=15, mood=10)
node("stars_end_night",
 "The wine is forgotten. So are the stars. The roof, as it turns out, is not the most comfortable place, so you do not stay there long.",
 "酒忘了，星星也忘了。事实证明屋顶并不是最舒服的地方，所以你们没在上面待太久。",
 "술도 잊고, 별도 잊었다. 알고 보니 지붕은 그리 편한 곳이 아니어서, 거기 오래 머물지는 않았다.",
 intim=5, night=True)
node("stars_end_kiss",
 "You kiss {0} under the stars, gently, mindful of the little one. {0} leans on your shoulder until the sky turns pale.",
 "你在星空下轻轻吻了对方，小心翼翼地顾着腹中的小家伙。{0}把头靠在你肩上，直到天色发白。",
 "뱃속의 아이를 생각해 별빛 아래 조심스럽게 입을 맞춘다. {0}은(는) 하늘이 밝아 올 때까지 당신 어깨에 머리를 기댄다.",
 intim=15, mood=10)
node("stars_end_tomorrow",
 "{0} groans, then laughs and leans on your shoulder. \"You are the least romantic cultivator under heaven. Mine, though.\"",
 "{0}哀叹一声，又笑着靠在你肩上：“你是天底下最不懂浪漫的修士。不过，是我的。”",
 "{0}이(가) 신음하더니 웃으며 어깨에 기댄다. \"넌 천하에서 제일 낭만 없는 수사야. 그래도, 내 거지.\"",
 intim=10)
node("stars_end_fix",
 "You fix the roof by starlight while {0} drinks both cups of wine and cheers every nail. Strangely, it is a lovely night.",
 "你借着星光修屋顶，{0}喝着两杯酒，你每钉一颗钉子就喝彩一声。说来奇怪，这一夜很美好。",
 "별빛 아래 지붕을 고치는 동안 {0}은(는) 술 두 잔을 마시며 못 하나 박을 때마다 환호한다. 이상하게도, 멋진 밤이다.",
 intim=5, mood=10)

# ---------------------------------------------------------------- cravings
node("crave",
 "Midnight. {0} shakes you awake. \"The baby wants a Jade Honey Peach.\" \"...The baby said that?\" \"The baby was very clear.\"",
 "半夜。{0}把你摇醒：“宝宝想吃玉蜜桃。”“……宝宝说的？”“宝宝说得很清楚。”",
 "한밤중. {0}이(가) 당신을 흔들어 깨운다. \"아기가 옥꿀복숭아가 먹고 싶대.\" \"...아기가 그랬어?\" \"아기가 아주 분명하게 말했어.\"",
 [o("Search the night market ({0} spirit stones)", "去夜市找（{0}灵石）", "야시장을 뒤진다 (영석 {0})", "crave_end_peach", cost=True, nomoney="crave_end_berries"),
  o("\"Can the baby wait until morning?\"", "“宝宝能等到天亮吗？”", "\"아기가 아침까지 기다려 줄 수 있을까?\"", "crave_wait")])
node("crave_wait",
 "{0} sniffs. Then, very softly: \"Our child will grow up knowing you didn't want them to have a peach.\"",
 "{0}吸了吸鼻子，然后轻轻地说：“我们的孩子长大后会知道，你连个桃子都不肯给他吃。”",
 "{0}이(가) 코를 훌쩍이더니, 아주 작게 말한다. \"우리 아이는 커서 알게 되겠지. 네가 복숭아 하나도 안 사 줬다는 걸.\"",
 [o("Get up and go", "爬起来就去", "벌떡 일어나 나간다", "crave_end_peach", cost=True, nomoney="crave_end_berries"),
  o("Offer a pickled radish instead", "递上一根腌萝卜", "대신 무장아찌를 건넨다", "crave_end_radish")])
node("crave_end_peach",
 "You come back at dawn with the peach, out of breath. {0} eats it in four bites, cries a little, and declares you the best spouse under heaven.",
 "你天亮时气喘吁吁地带着桃子回来。{0}四口吃完，哭了一小会儿，宣布你是天底下最好的道侣。",
 "새벽에 숨을 헐떡이며 복숭아를 들고 왔다. {0}은(는) 네 입에 다 먹고 조금 울더니, 당신을 천하 최고의 반려로 선포한다.",
 intim=20, mood=5)
node("crave_end_berries",
 "No money for a Jade Honey Peach; you come back with wild berries and scratched hands. {0} laughs, eats them all, and kisses the scratches.",
 "买不起玉蜜桃，你带回一把野果和一双被划破的手。{0}笑着全吃了，还亲了亲你手上的伤口。",
 "옥꿀복숭아를 살 돈이 없어 산딸기와 긁힌 손을 들고 왔다. {0}은(는) 웃으며 다 먹고, 긁힌 자리에 입을 맞춘다.",
 intim=10)
node("crave_end_radish",
 "{0} looks at the radish. The radish looks back. A few breaths later it is gone, and {0} asks for another. Pregnancy is a mystery.",
 "{0}看着萝卜，萝卜也看着{0}。几息之后萝卜没了，{0}又要了一根。怀孕真是个谜。",
 "{0}이(가) 무를 본다. 무도 {0}을(를) 본다. 몇 호흡 뒤 무는 사라졌고, {0}은(는) 하나 더 달라고 한다. 임신은 신비다.",
 intim=10, mood=5)


# ================================================================ generation
# python scripts/content/married-life-scenes.py  (from the repository root; needs `pip install opencc`)
# Writes: the node table (FamilyEvent.LifeScripts.cs), the texts family_life_* of features_localText.json (en / ch / tc
# from ch by OpenCC / kr; the ids of the existing keys kept, new keys take the next free ids; keys no longer used are
# removed, also from the 8 locale files), and docs/Taoist/Storylines/MarriedLife.md. Then translate the new or changed
# texts into the 8 locale languages: GuiGuBaHuang-ModLib/Translate/ai_bridge.py (remove the changed keys from the locale
# files first).
if __name__ == "__main__":
    import glob, json, os
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    conf = os.path.join(root, "3161035078", "ModProject", "ModConf")
    import opencc
    cc = opencc.OpenCC("s2t")
    for i, n in N.items():
        for t, d in n["o"]:
            for k in ("next", "nomoney", "fail", "preg"):
                if k in d: assert d[k] in N, (i, k, d[k])
        if not n["o"]: assert n["e"], i
    # node table
    L = ["// Generated by scripts/content/married-life-scenes.py (do not edit): the nodes of the scenes of married life",
         "// (6.6.2, FamilyEvent.MarriedLife). Texts: family_life_<node> (features_localText.json), options family_life_<node>_o<n>.",
         "using System.Collections.Generic;", "", "namespace MOD_nE7UL2.Mod", "{", "    public partial class FamilyEvent", "    {",
         "        /// <summary>The first node of each scene.</summary>",
         "        public static readonly Dictionary<LifeScene, string> LifeStart = new Dictionary<LifeScene, string>", "        {"]
    L += [f'            [LifeScene.{k}] = "{v}",' for k, v in START.items()]
    L += ["        };", "", "        /// <summary>The nodes of the scenes: a node with options leads on, a node without is an end (its effects).</summary>",
          "        public static readonly Dictionary<string, LifeNode> LifeNodes = Nodes("]
    items = []
    for i, n in N.items():
        if n["o"]:
            opts = []
            for t, d in n["o"]:
                a = [f'"{d["next"]}"']
                if d.get("cost"): a.append("cost: true")
                if "nomoney" in d: a.append(f'noMoney: "{d["nomoney"]}"')
                if d.get("explain"): a.append("explain: true")
                if "fail" in d: a.append(f'fail: "{d["fail"]}"')
                if "preg" in d: a.append(f'pregnant: "{d["preg"]}"')
                opts.append("Opt(" + ", ".join(a) + ")")
            items.append(f'            new LifeNode("{i}", ' + ", ".join(opts) + ")")
        else:
            e = n["e"]; a = [f'"{i}"']
            for k in ("intim", "mood", "life"):
                if k in e: a.append(f"{k}: {e[k]}")
            for k in ("exp", "rival", "night"):
                if e.get(k): a.append(f"{k}: true")
            items.append("            End(" + ", ".join(a) + ")")
    L += [",\n".join(items), "        );", "    }", "}", ""]
    open(os.path.join(root, "3161035078", "ModProject", "ModCode", "ModMain", "Mod", "FamilyEvent.LifeScripts.cs"), "w", encoding="utf-8", newline="\n").write("\n".join(L))
    # texts
    T = {}
    for i, n in N.items():
        en, ch, kr = n["t"]; T["family_life_" + i] = (en, ch, cc.convert(ch), kr)
        for j, (t, d) in enumerate(n["o"]):
            en, ch, kr = t; T[f"family_life_{i}_o{j + 1}"] = (en, ch, cc.convert(ch), kr)
    keep = lambda k: not k.startswith("family_life_") or k == "family_life_intim" or k in T
    def load(p):
        b = open(p, "rb").read(); return json.loads(b.decode("utf-8-sig")), b.startswith(b"\xef\xbb\xbf"), b"\r\n" in b
    def save(p, d, bom, crlf, indent):
        s = json.dumps(d, ensure_ascii=False, indent=indent) + "\n"
        if crlf: s = s.replace("\n", "\r\n")
        open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
    p = os.path.join(conf, "features_localText.json")
    d, bom, crlf = load(p)
    nid = min(int(x["id"]) for x in d) - 1
    d = [x for x in d if keep(x["key"])]
    have = {x["key"]: x for x in d}
    for k, (en, ch, tc, kr) in T.items():
        if k in have: have[k].update({"en": en, "ch": ch, "tc": tc, "kr": kr})
        else: d.append({"id": nid, "key": k, "en": en, "ch": ch, "tc": tc, "kr": kr}); nid -= 1
    save(p, d, bom, crlf, 2)
    for f in glob.glob(os.path.join(conf, "*", "features_localText.json")):
        d, bom, crlf = load(f); n0 = len(d); d = [x for x in d if keep(x["key"])]
        if len(d) != n0: save(f, d, bom, crlf, "\t")
    # docs
    names = {"Meal": "Meal (joy)", "Quarrel": "Quarrel (anger)", "Jealousy": "Jealousy (a lover of the player, or an NPC of the other sex with the player's intimacy 100+)",
             "Illness": "Illness (worry)", "Anniversary": "Anniversary (tenderness)", "DualCultivation": "Dual cultivation",
             "Stars": "Stars (romance)", "Cravings": "Cravings (the companion carries the player's child)"}
    M = ["# Married life — scenes (6.6.2)", "",
         "The scenes of married life of `FamilyEvent` (`Mod/FamilyEvent.MarriedLife.cs`, nodes `Mod/FamilyEvent.LifeScripts.cs`;",
         "texts `family_life_<node>` / `_o<n>` in `features_localText.json`). One scene every few months with a living NPC dao",
         "companion (6 % a month, 4 months apart at least, never the same twice in a row). Generated with the node table and",
         "the texts by `scripts/content/married-life-scenes.py` (edit the script, not this page); the 8 locale languages from",
         "`ai_bridge.py`.", "",
         "Conventions: `{0}` the companion, `{1}` the rival, `{2}` the exp; `▸` an option, `→` the next node; an end shows its",
         "effects (intimacy both ways, mood of the player, lifespan of the companion in months, exp + fatigue for both, the",
         "rival -30, a night); `[stones]` an option paying the stones of the scene (no money: the `else` node), `[trust]` the",
         "jealous companion believes with 40 + intimacy / 10 % (20..90; failed: the `else` node), `[pregnant]` the node when one",
         "of the two is pregnant (no night).", ""]
    def eff(e):
        q = []
        if e.get("intim") is not None: q.append(f"intimacy {e['intim']:+d}")
        if e.get("mood"): q.append(f"mood {e['mood']:+d}")
        if e.get("life"): q.append(f"lifespan {e['life']:+d} months")
        if e.get("exp"): q.append("exp 200 x grade each, fatigue +1 each")
        if e.get("rival"): q.append("rival -30 both ways")
        if e.get("night"): q.append("a night (SpendNight)")
        return ", ".join(q)
    for sc, start in START.items():
        M += [f"## {names[sc]}", ""]
        for i, n in N.items():
            if i != start and not i.startswith(start + "_"): continue
            if n["o"]:
                M += [f"**`{i}`** {n['t'][0]}", ""]
                for t, dd in n["o"]:
                    x = f"- ▸ {t[0]} → `{dd['next']}`"
                    if dd.get("cost"): x += f" [stones; else `{dd['nomoney']}`]"
                    if dd.get("explain"): x += f" [trust; else `{dd['fail']}`]"
                    if dd.get("preg"): x += f" [pregnant: `{dd['preg']}`]"
                    M.append(x)
                M.append("")
            else:
                M += [f"**`{i}`** *(end: {eff(n['e'])})* {n['t'][0]}", ""]
    open(os.path.join(root, "docs", "Taoist", "Storylines", "MarriedLife.md"), "w", encoding="utf-8", newline="\n").write("\n".join(M))
    print(f"{len(N)} nodes, {len(T)} texts")
