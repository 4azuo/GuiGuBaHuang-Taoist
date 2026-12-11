#!/usr/bin/env python3
"""
Storylines of the bounty hunter's life (6.6.2, docs/Taoist/11-Bounty-Hunters-Draft.md section 6): lines HA-HH.
python scripts/content/storylines-hunters.py (from the repository root; `pip install opencc`) writes:
- the texts story_<key> into 3161035078/ModProject/ModConf/story_localText.json (en / ch / tc from ch by OpenCC / kr;
  their own id block -1000024000.., ids of existing keys kept, keys of these lines no longer listed removed, also from
  the 8 locale files), then translate the new ones: GuiGuBaHuang-ModLib/Translate/ai_bridge.py;
- the quests of the lines (story_taskBase.json + story_task104.json, ids StoryEvent.TaskId: LINE_TASK_ID + 1 + the
  index of the line in StoryEvent.LINES: A..X are 0..23, then HA..HH);
- docs/Taoist/Storylines/HA-*.md .. HH-*.md (the dialogue, generated: edit this script, not the pages).
Tokens: {p} the player, {O} {S}... the roles of a line, {0}.. arguments given by the code.
"""

LINES = {
    "HA": ("HA-Old-Hunters-Last-Contract.md", "The Old Hunter's Last Contract", "hunter rank Hunter (2) in a town; `{O}` the old hunter, `{S}` his son"),
    "HB": ("HB-Wrong-Face.md", "The Wrong Face", "a bounty claimed by the player; `{W}` the widow, `{P}` the poster who lied"),
    "HC": ("HC-Hunted-Hunter.md", "Hunted Hunter", "hunter rank Famed Hunter (3); `{X}` `{Y}` `{Z}` the guild's three, `{G}` the guild master"),
    "HD": ("HD-Child-Who-Pays-In-Copper.md", "The Child Who Pays in Copper", "the player in a town; `{C}` the child, `{B}` the bandit, a sect elder's son"),
    "HE": ("HE-Bounty-On-My-Companion.md", "The Bounty on My Companion", "a bounty on the player's dao companion; `{P}` the companion, `{Q}` the poster"),
    "HF": ("HF-Price-Of-A-Name.md", "The Price of a Name", "3 anonymous bounties posted by the player; `{I}` the informant, `{B}` the blackmailer"),
    "HG": ("HG-Hunters-Apprentice.md", "The Hunter's Apprentice", "hunter rank Tracker (1), a young cultivator of realm 1-2 near; `{A}` the apprentice"),
    "HH": ("HH-Ghost-On-The-Board.md", "Ghost on the Board", "a bounty on the player, spirit sense 2+; `{G}` the hunter nobody has seen"),
}
ACTS = {"HA": 4, "HB": 3, "HC": 5, "HD": 4, "HE": 3, "HF": 3, "HG": 4, "HH": 3}

T = {}
def t(key, en, ch, kr):
    T[key] = (en, ch, kr)

# ================================================================ HA The Old Hunter's Last Contract
t("name_HA", "The Old Hunter's Last Contract", "老猎人的最后一单", "늙은 사냥꾼의 마지막 계약")
t("task_HA0", "A half-blind old hunter at the bounty board needs a partner.", "悬赏榜前一位半瞎的老猎人在找搭档。", "현상금 게시판 앞의 반쯤 눈먼 늙은 사냥꾼이 동료를 찾는다.")
t("task_HA1", "Learn the trade from {O}.", "跟{O}学这门手艺。", "{O}에게서 사냥꾼의 기술을 배워라.")
t("task_HA2", "Follow the trail of the demon lord's men.", "追踪魔头手下的踪迹。", "마두 수하들의 흔적을 쫓아라.")
t("task_HA3", "The last contract: decide how it ends.", "最后一单：决定它如何收场。", "마지막 계약: 어떻게 끝낼지 정하라.")
t("HA0_1", "An old man stands at the bounty board with his face an inch from the paper. One eye is milk-white; the other squints.", "一个老人站在悬赏榜前，脸几乎贴在纸上。一只眼睛白得像奶，另一只眯着。", "한 노인이 현상금 게시판 앞에서 종이에 얼굴을 바싹 대고 서 있다. 한쪽 눈은 우윳빛으로 하얗고, 다른 쪽은 가늘게 뜨고 있다.")
t("HA0_2", "{O}: \"Read me this one, would you? The demon lord of the eastern ridge. Big number. My last contract, if I can find a pair of young eyes to go with mine.\"", "{O}：“帮我念念这张？东岭的魔头。赏金不小。我这辈子最后一单，要是能找到一双年轻的眼睛陪我这双老眼。”", "{O}: \"이것 좀 읽어 주겠나? 동쪽 능선의 마두. 큰 액수지. 내 마지막 계약이야, 내 눈과 함께 갈 젊은 눈 한 쌍만 찾는다면.\"")
t("HA0_2_o1", "\"My eyes are yours.\"", "“我的眼睛借你。”", "\"내 눈을 빌려주지.\"")
t("HA0_2_o2", "\"Find someone else, old man.\"", "“找别人吧，老人家。”", "\"다른 사람을 찾으시오, 노인장.\"")
t("HA0_3", "{O}: \"Good. First you learn to look. Most hunters only see.\"", "{O}：“好。先学会看。大多数猎人只会瞧。”", "{O}: \"좋아. 먼저 살피는 법을 배우게. 대부분의 사냥꾼은 보기만 하지.\"")
t("HA1_1", "{O} kneels by a muddy road and sniffs a broken twig.\n{O}: \"Three ways to catch anything that walks. Pick the one you'll practise.\"", "{O}跪在泥路边，嗅了嗅一根折断的树枝。\n{O}：“抓住任何会走路的东西有三种法子。挑一种去练。”", "{O}이(가) 진흙길 옆에 무릎을 꿇고 부러진 나뭇가지 냄새를 맡는다.\n{O}: \"걸어 다니는 건 뭐든 잡는 방법이 세 가지 있지. 연습할 걸 골라.\"")
t("HA1_o1", "The trail: read what it left", "循迹：读它留下的东西", "흔적: 남긴 것을 읽는다")
t("HA1_o2", "The bait: make it come to you", "诱饵：让它自己来", "미끼: 스스로 오게 만든다")
t("HA1_o3", "Patience: wait where it must pass", "耐心：守在它必经之处", "인내: 반드시 지나갈 곳에서 기다린다")
t("HA1_2", "{O}: \"Now hunt me. I'm old and half blind. You should win. Should.\"", "{O}：“现在来猎我。我又老又半瞎。你应该赢。应该。”", "{O}: \"이제 나를 사냥해 봐. 나는 늙고 반쯤 눈이 멀었어. 자네가 이겨야지. 이겨야 하고말고.\"")
t("HA1_3", "{O} dusts himself off, grinning.\n{O}: \"You'll do. The demon lord keeps his men in the reed marsh. We start there.\"", "{O}掸掸身上的土，咧嘴一笑。\n{O}：“你行。魔头的手下藏在芦苇荡里。就从那儿开始。”", "{O}이(가) 흙을 털며 씩 웃는다.\n{O}: \"쓸 만하군. 마두는 수하들을 갈대 늪에 두고 있지. 거기서 시작하자.\"")
t("HA2_1", "Tracks in the reeds, fresh and careless. Something big waits at the end of them.", "芦苇里有新鲜而杂乱的足迹。足迹尽头有个大家伙在等着。", "갈대밭에 새롭고 허술한 발자국이 있다. 그 끝에서 커다란 무언가가 기다린다.")
t("HA2_lost", "The beast drives you both out of the marsh. {O} binds your wound and says nothing; you try again in half a year.", "那妖兽把你们俩赶出了芦苇荡。{O}给你包扎伤口，一言不发；半年后你们再试。", "요수가 둘을 늪 밖으로 몰아낸다. {O}은(는) 말없이 상처를 싸매 준다. 반년 뒤 다시 시도한다.")
t("HA2_2", "On the beast's collar hangs a copy of the contract. At the bottom, in a neat hand: the name of the poster - {S}.\n{O} cannot read it. You can.", "妖兽的项圈上挂着一份悬赏的抄本。底下有一行工整的字：发布者——{S}。\n{O}看不清。你看得清。", "요수의 목걸이에 계약서 사본이 걸려 있다. 맨 아래, 단정한 글씨로: 게시자 - {S}.\n{O}은(는) 읽을 수 없다. 당신은 읽을 수 있다.")
t("HA2_3", "That night {S} finds you alone.\n{S}: \"He's my father. The demon lord's den is a trap, and the trap is the point. He wants to die hunting - let him. Here, for your trouble.\"", "那天夜里{S}单独找到你。\n{S}：“他是我父亲。魔头的巢穴是个陷阱，陷阱就是目的。他想死在猎场上——成全他吧。这是给你的辛苦钱。”", "그날 밤 {S}이(가) 홀로 있는 당신을 찾아온다.\n{S}: \"그는 내 아버지요. 마두의 소굴은 함정이고, 함정이 목적이지. 그는 사냥하다 죽고 싶어 하오 - 그렇게 두시오. 여기, 수고비요.\"")
t("HA2_o1", "Tell {O} everything", "把一切告诉{O}", "{O}에게 모두 말한다")
t("HA2_o2", "Take the money ({0} spirit stones)", "收下钱（{0}灵石）", "돈을 받는다 (영석 {0})")
t("HA2_o3", "Say nothing and keep hunting", "什么都不说，继续追猎", "아무 말 없이 사냥을 계속한다")
t("HA3_betray", "You let {O} go into the den alone. He never comes out. {S} inherits a house and a bow he never uses.", "你让{O}独自进了巢穴。他再没出来。{S}继承了一座宅子和一张他从不用的弓。", "당신은 {O}을(를) 홀로 소굴에 들여보낸다. 그는 다시 나오지 않는다. {S}은(는) 집 한 채와 쓰지도 않을 활 하나를 물려받는다.")
t("HA3_told", "{O} is quiet for a long time.\n{O}: \"My boy wrote that. Huh. He always had nice handwriting.\"\nHe strings his bow.\n{O}: \"So. Do we finish the contract, or do I go home and die in bed like a coward?\"", "{O}沉默了很久。\n{O}：“是我儿子写的。嘿。他的字一直写得好看。”\n他给弓上了弦。\n{O}：“那么。是把这单做完，还是我回家像个懦夫一样死在床上？”", "{O}은(는) 오랫동안 말이 없다.\n{O}: \"내 아들이 썼군. 허. 그 애는 늘 글씨가 고왔지.\"\n그가 활시위를 건다.\n{O}: \"그래서. 계약을 끝낼까, 아니면 집에 가서 겁쟁이처럼 침대에서 죽을까?\"")
t("HA3_silent", "At the mouth of the den {O} stops and sniffs the air.\n{O}: \"Smells like a trap. Smells like my son's cologne, too. You knew.\"\nHe strings his bow anyway.\n{O}: \"Well? In or out?\"", "到了巢穴口，{O}停下来嗅了嗅。\n{O}：“一股陷阱的味道。还有我儿子的熏香味。你知道的。”\n他还是给弓上了弦。\n{O}：“怎么说？进还是不进？”", "소굴 입구에서 {O}이(가) 멈춰 공기 냄새를 맡는다.\n{O}: \"함정 냄새가 나는군. 내 아들 향수 냄새도. 자네 알고 있었지.\"\n그래도 그는 활시위를 건다.\n{O}: \"그래서? 들어갈 건가, 말 건가?\"")
t("HA3_o1", "\"We finish it. Together.\"", "“做完它。一起。”", "\"끝내자. 함께.\"")
t("HA3_o2", "\"Go home, old man. Live.\"", "“回家吧，老人家。活下去。”", "\"집에 가시오, 노인장. 살아요.\"")
t("HA3_2", "The demon lord is waiting, as promised. So is the trap. Neither expected two of you.", "魔头果然在等，陷阱也在。谁都没料到来的是两个人。", "약속대로 마두가 기다리고 있다. 함정도. 둘 다 두 사람이 올 줄은 몰랐다.")
t("HA3_lost", "The demon lord escapes into the hills. {O} laughs until he coughs.\n{O}: \"Next spring, then. I'm not dying before I see that one hang.\"", "魔头逃进了山里。{O}笑到咳嗽。\n{O}：“那就明年春天。不亲眼看着他伏诛，我可不死。”", "마두가 산으로 달아난다. {O}은(는) 기침이 나도록 웃는다.\n{O}: \"그럼 내년 봄이군. 저놈 목 매다는 걸 보기 전엔 안 죽네.\"")
t("endHA_Partner", "The demon lord falls. {O} sits down on his body and lights a pipe.\n{O}: \"Last contract, done. Here - the old ways. Look where the grass is bent, not where it's broken. You'll find anyone.\"", "魔头倒下了。{O}一屁股坐在尸体上，点起烟斗。\n{O}：“最后一单，了结。给你——老法子。看草弯的地方，别看草断的地方。谁你都找得到。”", "마두가 쓰러진다. {O}은(는) 그 몸 위에 걸터앉아 곰방대에 불을 붙인다.\n{O}: \"마지막 계약, 끝. 자 - 옛 방식이야. 풀이 꺾인 곳 말고 휜 곳을 보게. 누구든 찾을 수 있을 걸세.\"")
t("endHA_Retirement", "{O} unstrings the bow and hands it to you.\n{O}: \"Fine. I'll go home. I'll even talk to my boy. Don't tell anyone a youngster talked me out of a fight.\"", "{O}卸下弓弦，把弓递给你。\n{O}：“行吧。我回家。我甚至会跟我儿子谈谈。别告诉别人我是被个年轻人劝下的。”", "{O}이(가) 활시위를 풀어 활을 당신에게 건넨다.\n{O}: \"좋아. 집에 가지. 아들 녀석과 얘기도 해 보고. 젊은 놈한테 싸움을 말려졌다고 아무한테도 말하지 말게.\"")
t("endHA_Betrayal", "{S} pays as promised. The money is heavy. Some nights, so is the silence.", "{S}如约付了钱。钱很沉。有些夜里，沉默也一样沉。", "{S}은(는) 약속대로 돈을 치른다. 돈은 무겁다. 어떤 밤에는 침묵도 그렇다.")
t("end_HA_Partner", "Partner", "搭档", "동료")
t("end_HA_Retirement", "Retirement", "归隐", "은퇴")
t("end_HA_Betrayal", "Betrayal", "背弃", "배신")

# ================================================================ HB The Wrong Face
t("name_HB", "The Wrong Face", "认错的脸", "잘못된 얼굴")
t("task_HB0", "A widow says the man you killed for a bounty was innocent.", "一位寡妇说，你为赏金杀的人是无辜的。", "한 과부가 당신이 현상금 때문에 죽인 자가 무고했다고 말한다.")
t("task_HB1", "Find out who lied, and why.", "查清是谁撒了谎，为什么。", "누가, 왜 거짓말을 했는지 알아내라.")
t("task_HB2", "Face {P}, the poster.", "去见发布悬赏的{P}。", "현상금 게시자 {P}와(과) 맞서라.")
t("HB0_1", "A woman in white mourning blocks the road, a paper in her hand: the bounty you claimed, its corner stained.", "一个披麻戴孝的女人拦住去路，手里拿着一张纸：是你领过赏的那张悬赏，角上沾着污迹。", "흰 상복을 입은 여인이 길을 막는다. 손에 든 종이는 당신이 받아 간 현상금, 귀퉁이가 얼룩져 있다.")
t("HB0_2", "{W}: \"My husband never stole a thing in his life. Someone paid the board to have him killed, and you were the knife.\"", "{W}：“我丈夫这辈子没偷过一样东西。有人花钱让悬赏榜杀了他，而你是那把刀。”", "{W}: \"내 남편은 평생 아무것도 훔친 적 없어요. 누군가 게시판에 돈을 내고 그를 죽이게 했고, 당신이 그 칼이었죠.\"")
t("HB0_2_o1", "\"Show me.\"", "“拿出证据。”", "\"보여 주시오.\"")
t("HB0_2_o2", "\"A bounty is a bounty.\"", "“悬赏就是悬赏。”", "\"현상금은 현상금이오.\"")
t("HB0_cold", "{W} lets the paper fall in the mud and walks away without another word.", "{W}让那张纸掉进泥里，一句话没说就走了。", "{W}은(는) 종이를 진흙에 떨어뜨리고 한마디 없이 떠난다.")
t("HB1_1", "The board keeps no names of posters, only of rewards. You will have to dig.", "悬赏榜只记赏金，不记发布者的名字。你得自己去挖。", "게시판은 게시자의 이름이 아니라 현상금만 기록한다. 직접 파헤쳐야 한다.")
t("HB1_o1", "Buy the poster's past from the informants ({0} spirit stones)", "向线人买发布者的底细（{0}灵石）", "정보원에게서 게시자의 과거를 산다 (영석 {0})")
t("HB1_o2", "Read the clerk with your spirit sense", "用神识探查书吏", "신식으로 서기를 읽는다")
t("HB1_o3", "Ask around the market, slowly", "在集市上慢慢打听", "시장에서 천천히 수소문한다")
t("HB1_need_sense", "Your spirit sense is too weak to read anyone yet (level 2 needed).", "你的神识还太弱，读不了人（需要2级）。", "아직 신식이 약해 누구도 읽을 수 없다 (2레벨 필요).")
t("HB1_2", "The answer is a name you have heard: {P}. The dead man owned a spirit field beside {P}'s. Since his death, {P} owns both.", "答案是一个你听过的名字：{P}。死者的灵田就在{P}的旁边。他一死，两块田都归了{P}。", "답은 들어 본 이름이다: {P}. 죽은 자는 {P}의 땅 옆에 영전을 갖고 있었다. 그가 죽은 뒤로 {P}이(가) 두 땅을 다 가졌다.")
t("HB2_1", "{P} receives you in a garden of rare herbs, smiling.\n{P}: \"Everyone posts a little lie now and then. You were paid. Here, be paid again, and let the widow cry somewhere else.\"", "{P}在满是珍稀灵草的园子里笑着接待你。\n{P}：“谁都偶尔发个小谎嘛。你拿了钱。来，再拿一次，让那寡妇换个地方哭去。”", "{P}이(가) 희귀한 약초 정원에서 웃으며 당신을 맞는다.\n{P}: \"누구나 가끔 작은 거짓말쯤 올리지. 당신은 돈을 받았잖소. 자, 한 번 더 받고, 그 과부는 다른 데 가서 울게 하시오.\"")
t("HB2_o1", "\"You'll answer for it.\"", "“你得为此付出代价。”", "\"대가를 치러야 할 거요.\"")
t("HB2_o2", "Take the money ({0} spirit stones)", "收下钱（{0}灵石）", "돈을 받는다 (영석 {0})")
t("HB2_o3", "Tell the widow everything, then walk away", "把一切告诉寡妇，然后离开", "과부에게 모두 말하고 떠난다")
t("HB2_lost", "{P}'s guards throw you out of the garden. The herbs smell of money. You will come back.", "{P}的护卫把你扔出了园子。那些灵草散发着钱的味道。你还会回来的。", "{P}의 호위들이 당신을 정원 밖으로 내던진다. 약초에서 돈 냄새가 난다. 당신은 다시 올 것이다.")
t("endHB_Justice", "{W} posts the truth on the same board, with her own savings: a bounty on {P}.\n{W}: \"Let the knife turn.\"", "{W}用自己的积蓄，在同一块悬赏榜上贴出了真相：悬赏{P}。\n{W}：“让刀转个方向。”", "{W}은(는) 자기 저축으로 같은 게시판에 진실을 올린다: {P}에 대한 현상금.\n{W}: \"칼이 방향을 돌리게 하세요.\"")
t("endHB_Silence", "The stones are good. The widow's face, at the edge of the market, is not. You stop going to that market.", "灵石是好灵石。集市边上寡妇的那张脸，就不好了。你再也不去那个集市。", "영석은 좋다. 시장 가장자리에 선 과부의 얼굴은 그렇지 않다. 당신은 그 시장에 더는 가지 않는다.")
t("endHB_Guilt", "{W} listens to the end.\n{W}: \"Then it was both of you. Go. I won't curse you. You'll do it yourself.\"", "{W}听你说完。\n{W}：“那就是你们两个。走吧。我不咒你。你自己会咒自己的。”", "{W}은(는) 끝까지 듣는다.\n{W}: \"그럼 둘 다였군요. 가세요. 저주하지 않을게요. 스스로 하게 될 테니.\"")
t("end_HB_Justice", "Justice", "公道", "정의")
t("end_HB_Silence", "Silence", "缄默", "침묵")
t("end_HB_Guilt", "Guilt", "愧疚", "죄책감")

# ================================================================ HC Hunted Hunter
t("name_HC", "Hunted Hunter", "猎人被猎", "사냥당하는 사냥꾼")
t("task_HC0", "The Crow Guild wants a famous hunter out of its way.", "鸦羽会想除掉一个碍事的名猎人。", "까마귀 길드가 거슬리는 유명 사냥꾼을 치우려 한다.")
t("task_HC1", "The first of the guild's three: the poisoner.", "鸦羽会三人之一：毒师。", "길드의 셋 중 첫째: 독술사.")
t("task_HC2", "The second: the archer who never comes near.", "第二个：从不靠近的弓手。", "둘째: 결코 다가오지 않는 궁수.")
t("task_HC3", "The third: a face you trust.", "第三个：一张你信任的脸。", "셋째: 당신이 믿는 얼굴.")
t("task_HC4", "The guild master comes himself.", "会首亲自来了。", "길드장이 직접 온다.")
t("HC0_1", "A black feather is nailed to the bounty board, through the notice that names you. Underneath: a bounty on you, posted by the Crow Guild.", "一根黑羽毛钉在悬赏榜上，正好穿过写着你名字的告示。下面是一张悬赏：鸦羽会悬赏你。", "검은 깃털 하나가 당신의 이름이 적힌 고시를 꿰뚫고 게시판에 박혀 있다. 그 아래: 까마귀 길드가 올린 당신의 현상금.")
t("HC0_2", "A note in the feather's quill:\n\"Famous hunters are bad for business. Join the Crow Guild, or be removed. Three of ours are already on your trail. - {G}\"", "羽管里塞着一张纸条：\n“名猎人坏了生意。加入鸦羽会，或者被除掉。我们的三个人已经跟上你了。——{G}”", "깃대 속에 쪽지가 있다:\n\"유명한 사냥꾼은 장사에 해롭지. 까마귀 길드에 들어오든가, 치워지든가. 우리 셋이 이미 네 뒤를 밟고 있다. - {G}\"")
t("HC0_o1", "Burn the note", "烧掉纸条", "쪽지를 태운다")
t("HC0_o2", "Keep it as a souvenir", "留作纪念", "기념으로 간직한다")
t("HC1_1", "The tea in the inn tastes of almonds. You know that taste. The waiter at the door is not a waiter.", "客栈里的茶有杏仁味。你认得这味道。门口那个伙计不是伙计。", "객잔의 차에서 아몬드 맛이 난다. 아는 맛이다. 문가의 점원은 점원이 아니다.")
t("HC1_won", "{X} falls, a dozen little bottles rolling out of the sleeves. One feather fewer.", "{X}倒下了，袖子里滚出十几个小瓶子。少了一根羽毛。", "{X}이(가) 쓰러지고 소매에서 작은 병 십여 개가 굴러 나온다. 깃털 하나가 줄었다.")
t("HC1_lost", "{X} slips away. The poison stays: you spend half a year sweating it out.", "{X}溜走了。毒却留下了：你花了半年才把它逼出来。", "{X}은(는) 빠져나갔다. 독은 남았다: 반년이나 땀으로 빼내야 했다.")
t("HC2_1", "An arrow takes your hat off from three hills away. A second one is already in the air.", "一支箭从三座山外射掉了你的帽子。第二支已经在空中了。", "세 언덕 너머에서 날아온 화살이 모자를 날린다. 두 번째 화살이 이미 날아오고 있다.")
t("HC2_won", "You run the arrows down to their source. {Y} drops the bow at last. Two feathers fewer.", "你顶着箭雨一路冲到放箭的地方。{Y}终于丢下了弓。少了两根羽毛。", "화살을 거슬러 쏜 자에게까지 달려간다. {Y}이(가) 마침내 활을 떨군다. 깃털 둘이 줄었다.")
t("HC2_lost", "The arrows stop as suddenly as they started. {Y} will try again.", "箭雨突然停了，就像它突然开始一样。{Y}还会再来。", "화살이 시작될 때처럼 갑자기 멈춘다. {Y}은(는) 다시 올 것이다.")
t("HC3_1", "An old friend waves at you across the street - but the friend you know walks with a limp, and this one does not.", "一个老朋友在街对面朝你招手——可你认识的那位走路是瘸的，这位不是。", "옛 친구가 길 건너에서 손을 흔든다 - 그런데 당신이 아는 친구는 다리를 저는데, 이자는 그렇지 않다.")
t("HC3_o1", "Strike first", "先下手", "먼저 친다")
t("HC3_o2", "Play along and wait", "将计就计，等它出手", "장단을 맞추며 기다린다")
t("HC3_stabbed", "The knife comes out of the embrace, as you knew it would. You knew, and it still cuts.", "刀从拥抱里刺出来，正如你所料。你料到了，可还是被划伤了。", "예상대로 포옹 속에서 칼이 나온다. 알고 있었는데도, 베인다.")
t("HC3_won", "The face peels away from {Z} like wet paper. Three feathers fewer.", "那张脸像湿纸一样从{Z}脸上剥落。少了三根羽毛。", "얼굴이 젖은 종이처럼 {Z}에게서 벗겨진다. 깃털 셋이 줄었다.")
t("HC4_1", "{G} walks into the town square alone, in a cloak of black feathers.\n{G}: \"Three of my best. You are bad for business, {p}. So: buy in, pay off, or fight me for the guild.\"", "{G}披着黑羽大氅，独自走进城中广场。\n{G}：“我最好的三个人。你真是坏了生意，{p}。那么：入伙、花钱了事，还是跟我打一场，赢了鸦羽会归你。”", "{G}이(가) 검은 깃털 망토를 걸치고 홀로 광장에 들어선다.\n{G}: \"내 최고의 셋을. 넌 장사에 해롭구나, {p}. 그러니: 들어오든가, 돈으로 끝내든가, 길드를 걸고 나와 싸우든가.\"")
t("HC4_o1", "\"I'll fight you for the guild.\"", "“为鸦羽会，跟你打。”", "\"길드를 걸고 싸우겠다.\"")
t("HC4_o2", "\"A truce. Name your price.\" ({0} spirit stones)", "“休战。开个价吧。”（{0}灵石）", "\"휴전이다. 값을 불러라.\" (영석 {0})")
t("HC4_o3", "\"I hunt alone.\" Walk away", "“我独来独往。”转身离开", "\"난 혼자 사냥한다.\" 걸어 나간다")
t("HC4_lost", "{G} stands over you and plucks one feather from the cloak to drop on your chest.\n{G}: \"Not today. Come back when you are worth the trouble.\"", "{G}站在你面前，从大氅上拔下一根羽毛丢在你胸口。\n{G}：“今天不行。等你值得我费事了再来。”", "{G}이(가) 당신을 내려다보며 망토에서 깃털 하나를 뽑아 가슴 위에 떨군다.\n{G}: \"오늘은 아니다. 수고할 가치가 생기면 다시 와라.\"")
t("endHC_GuildMaster", "The black cloak is yours now, and so are its debts and its hunters. The guild's boards across the land carry your mark.", "那件黑羽大氅如今归你了，连同它的债和它的猎人。各地鸦羽会的悬赏榜上都刻着你的标记。", "검은 망토는 이제 당신의 것이다. 그 빚과 사냥꾼들까지. 온 땅의 길드 게시판에 당신의 표식이 새겨진다.")
t("endHC_Truce", "{G} counts the stones twice.\n{G}: \"Peace, then. The Crow Guild forgets your name. Try to make it easy for us.\"", "{G}把灵石数了两遍。\n{G}：“那就讲和。鸦羽会会忘了你的名字。尽量别让我们难做。”", "{G}이(가) 영석을 두 번 센다.\n{G}: \"그럼 평화다. 까마귀 길드는 네 이름을 잊는다. 우리를 귀찮게 하지 마라.\"")
t("endHC_LoneWolf", "You walk away. Behind you, {G} laughs - but no feather follows you out of town. A hunter who answers to nobody is a story told in every inn.", "你转身离开。身后{G}笑了起来——但没有一根羽毛跟你出城。一个谁也不听命的猎人，成了每家客栈里的故事。", "당신은 걸어 나간다. 뒤에서 {G}이(가) 웃지만, 깃털 하나도 마을 밖까지 따라오지 않는다. 누구에게도 고개 숙이지 않는 사냥꾼은 모든 객잔의 이야깃거리가 된다.")
t("end_HC_GuildMaster", "Guild Master", "会首", "길드장")
t("end_HC_Truce", "Truce", "休战", "휴전")
t("end_HC_LoneWolf", "Lone Wolf", "独狼", "외로운 늑대")

# ================================================================ HD The Child Who Pays in Copper
t("name_HD", "The Child Who Pays in Copper", "以铜钱为酬的孩子", "동전으로 값을 치르는 아이")
t("task_HD0", "A child at the bounty board offers a handful of copper.", "悬赏榜前，一个孩子捧着一把铜钱。", "현상금 게시판 앞에서 한 아이가 동전 한 줌을 내민다.")
t("task_HD1", "Find the bandit who burned the village.", "找到烧了村子的山贼。", "마을을 불태운 산적을 찾아라.")
t("task_HD2", "What becomes of the bandit.", "山贼的下场。", "산적의 최후.")
t("task_HD3", "The elder of {B}'s sect comes for his son's killer.", "{B}所在宗门的长老来找杀子仇人了。", "{B}의 종문 장로가 아들의 원수를 찾아온다.")
t("HD0_1", "The clerk of the bounty board is shooing a child away. The child holds out both hands: eleven copper coins, green with age.", "悬赏榜的书吏正在赶一个孩子走。孩子伸出双手：十一枚铜钱，锈得发绿。", "현상금 게시판의 서기가 아이를 쫓아내고 있다. 아이가 두 손을 내민다: 오래되어 녹이 슨 동전 열한 닢.")
t("HD0_2", "{C}: \"The bandit with the burned ear set fire to our village. Mother is gone. This is all of it. Is it enough for a head?\"", "{C}：“耳朵烧伤的那个山贼放火烧了我们村。娘没了。这是全部的钱。够买一颗人头吗？”", "{C}: \"귀가 탄 산적이 우리 마을에 불을 질렀어요. 엄마가 없어졌어요. 이게 전부예요. 머리 하나 값으로 충분해요?\"")
t("HD0_o1", "\"Keep your coins. I'll go.\"", "“钱留着。我去。”", "\"동전은 넣어 둬. 내가 가마.\"")
t("HD0_o2", "\"It's enough.\" Take the copper", "“够了。”收下铜钱", "\"충분하다.\" 동전을 받는다")
t("HD0_o3", "\"Go home, child.\"", "“回家去吧，孩子。”", "\"집에 가거라, 얘야.\"")
t("HD0_no", "{C} closes the hands around the coins and goes to ask the next cultivator.", "{C}攥紧铜钱，去问下一个修士了。", "{C}은(는) 동전을 꼭 쥐고 다음 수사에게 물으러 간다.")
t("HD1_1", "The village is ash and chimney stones. In the ash, boot prints - good boots, sect boots.", "村子只剩灰烬和烟囱石。灰里有靴印——好靴子，宗门的靴子。", "마을은 재와 굴뚝 돌뿐이다. 재 속에 장화 자국 - 좋은 장화, 종문의 장화다.")
t("HD1_2", "{B} is drinking under a tree, the burned ear plain to see.\n{B}: \"A hunter? For that village? My father is an elder of the {0}. Walk away rich, or don't walk away.\"", "{B}在树下喝酒，烧伤的耳朵一目了然。\n{B}：“猎人？为了那个村子？我爹是{0}的长老。要么发财走人，要么别想走。”", "{B}이(가) 나무 아래서 술을 마시고 있다. 탄 귀가 훤히 보인다.\n{B}: \"사냥꾼? 그 마을 때문에? 내 아버지는 {0}의 장로다. 부자가 되어 걸어 나가든가, 아예 못 걸어 나가든가.\"")
t("HD1_o1", "Fight him", "跟他打", "싸운다")
t("HD1_o2", "Drag him to his sect for judgment", "把他押回宗门受审", "종문으로 끌고 가 심판받게 한다")
t("HD1_o3", "Take the bribe ({1} spirit stones)", "收下贿赂（{1}灵石）", "뇌물을 받는다 (영석 {1})")
t("HD1_lost", "{B} laughs and walks off with your blood on his boots. The child is still waiting.", "{B}大笑着走了，靴子上沾着你的血。那孩子还在等。", "{B}은(는) 장화에 당신의 피를 묻힌 채 웃으며 가 버린다. 아이는 아직 기다리고 있다.")
t("HD1_judged", "The sect hall is cold. The elders look at their colleague's son, at you, at the ash on your boots. They take him away in chains.", "宗门大殿很冷。长老们看看同门的儿子，看看你，看看你靴上的灰。他们给他戴上锁链带走了。", "종문의 전각은 차갑다. 장로들이 동료의 아들을, 당신을, 당신 장화의 재를 본다. 그들은 그를 쇠사슬로 묶어 데려간다.")
t("HD1_bribed", "The stones are heavy. On the way back you take another road, so as not to pass the bounty board.", "灵石沉甸甸的。回去的路上你绕了道，免得经过悬赏榜。", "영석이 묵직하다. 돌아오는 길에 게시판을 지나지 않으려고 다른 길로 간다.")
t("HD2_1", "{C} runs to meet you at the bounty board.\n{C}: \"Is it done?\"", "{C}在悬赏榜前跑过来迎你。\n{C}：“办完了吗？”", "{C}이(가) 게시판 앞으로 뛰어와 당신을 맞는다.\n{C}: \"끝났어요?\"")
t("HD3_1", "An old man in the robes of the {0} stands in the road, very still.\nElder: \"My son had an ear burned as a child. I always said it would bring him bad luck. It brought him you.\"", "一个身穿{0}服饰的老人一动不动地站在路中间。\n长老：“我儿子小时候烧伤了一只耳朵。我总说那会给他带来厄运。它给他带来了你。”", "{0}의 옷을 입은 노인이 길 한가운데 꼼짝 않고 서 있다.\n장로: \"내 아들은 어릴 때 귀를 데었지. 그게 불운을 부를 거라고 늘 말했는데. 그게 너를 불렀구나.\"")
t("HD3_after", "Whatever happened on that road, the {0} will not forget your name.", "不管那条路上发生了什么，{0}都不会忘记你的名字。", "그 길에서 무슨 일이 있었든, {0}은(는) 당신의 이름을 잊지 않을 것이다.")
t("endHD_Hero", "{C} tells the whole town. By evening the town knows; by spring, so do the next three. Nobody asks how much you were paid.", "{C}把事情告诉了全城。到傍晚全城都知道了；到春天，邻近三座城也知道了。没人问你拿了多少钱。", "{C}이(가) 온 마을에 이야기한다. 저녁이면 온 마을이, 봄이면 이웃 세 마을이 안다. 아무도 얼마 받았냐고 묻지 않는다.")
t("endHD_Copper", "{C} watches you put the eleven coins in your sleeve, one by one, as if they were spirit stones.\nYou keep them. You never spend them.", "{C}看着你把十一枚铜钱一枚一枚收进袖子，像收灵石一样郑重。\n你一直留着它们，从来没花过。", "{C}은(는) 당신이 동전 열한 닢을 영석처럼 하나하나 소매에 넣는 것을 지켜본다.\n당신은 그것을 간직한다. 결코 쓰지 않는다.")
t("endHD_Wrath", "The {0} posts a price on your head. In the village that burned, someone plants a tree with your name on a board beside it.", "{0}悬赏了你的人头。在那座被烧的村子里，有人种了一棵树，旁边的木牌上写着你的名字。", "{0}이(가) 당신의 목에 값을 건다. 불탄 마을에서 누군가 나무 한 그루를 심고, 그 옆 팻말에 당신의 이름을 적는다.")
t("end_HD_Hero", "Hero of the Village", "乡里英雄", "마을의 영웅")
t("end_HD_Copper", "Paid in Copper", "铜钱之酬", "동전의 대가")
t("end_HD_Wrath", "The Elder's Wrath", "长老之怒", "장로의 분노")

# ================================================================ HE The Bounty on My Companion
t("name_HE", "The Bounty on My Companion", "道侣的悬赏", "도려의 현상금")
t("task_HE0", "Your dao companion's face is on the bounty board.", "你道侣的脸出现在悬赏榜上。", "당신 도려의 얼굴이 현상금 게시판에 있다.")
t("task_HE1", "Hear {P}'s past.", "听{P}讲过去的事。", "{P}의 과거를 들어라.")
t("task_HE2", "Meet {Q}, who posted the bounty.", "去见发布悬赏的{Q}。", "현상금을 올린 {Q}을(를) 만나라.")
t("HE0_1", "The new notice on the board has a face you know better than your own: {P}.", "悬赏榜上的新告示上，是一张你比自己的脸还熟的脸：{P}。", "게시판의 새 고시에 당신 자신의 얼굴보다 잘 아는 얼굴이 있다: {P}.")
t("HE0_2", "{P} reads it over your shoulder and goes pale.\n{P}: \"Don't look at me like that. I'll explain. Not here.\"", "{P}从你肩后看了一眼，脸色发白。\n{P}：“别那样看着我。我会解释的。别在这儿。”", "{P}이(가) 당신 어깨 너머로 읽고 창백해진다.\n{P}: \"그렇게 보지 마. 설명할게. 여기선 말고.\"")
t("HE0_o1", "\"Then explain at home.\"", "“那就回家说。”", "\"그럼 집에서 설명해.\"")
t("HE0_o2", "Tear the notice down", "撕下告示", "고시를 찢어 버린다")
t("HE1_1", "{P}: \"Before you, I was a hunter. One job, a long time ago - I took the wrong head. The family never forgot. Now they have the money to remember.\"", "{P}：“在遇见你之前，我是个猎人。很久以前有一单——我取错了人头。那家人从没忘记。如今他们有钱记起来了。”", "{P}: \"당신을 만나기 전에 난 사냥꾼이었어. 오래전 한 건 - 엉뚱한 목을 베었지. 그 가족은 잊지 않았어. 이제 기억할 돈이 생긴 거야.\"")
t("HE1_o1", "\"Then we face it together.\"", "“那我们一起面对。”", "\"그럼 함께 맞서자.\"")
t("HE1_o2", "\"We bury it: I'll pay the town to clear your name.\" ({0} spirit stones)", "“把它埋了：我向城里赔钱，洗清你的名字。”（{0}灵石）", "\"묻어 버리자: 내가 마을에 돈을 내고 네 이름을 씻겠어.\" (영석 {0})")
t("HE1_o3", "\"You lied to me all these years.\"", "“这些年你一直在骗我。”", "\"그 오랜 세월 날 속였군.\"")
t("HE1_buried", "The clerk strikes the notice off the board. {P} holds your hand all the way home and does not say a word about the past again. Neither do you.", "书吏把告示从榜上划掉了。{P}一路牵着你的手回家，再也没提过从前的事。你也没有。", "서기가 게시판에서 고시를 지운다. {P}은(는) 집에 오는 내내 당신의 손을 잡고, 다시는 과거를 말하지 않는다. 당신도.")
t("HE1_cold", "{P} looks at you for a long moment, then packs a bag.\n{P}: \"I'll handle my own past. I always have.\"", "{P}看了你很久，然后收拾了包袱。\n{P}：“我自己的过去，我自己来扛。一直都是。”", "{P}은(는) 한참 당신을 바라보다가 짐을 싼다.\n{P}: \"내 과거는 내가 감당할게. 늘 그래 왔어.\"")
t("HE2_1", "{Q} is waiting at the old grave, older than you expected, and tired.\n{Q}: \"You're the one who married the hunter. Step aside. This is between my brother's ghost and that one.\"", "{Q}在那座旧坟前等着，比你想的老，也比你想的疲惫。\n{Q}：“你就是嫁给那个猎人的人。让开。这是我哥哥的鬼魂和那人之间的事。”", "{Q}이(가) 오래된 무덤 앞에서 기다리고 있다. 생각보다 늙고, 지쳐 있다.\n{Q}: \"당신이 그 사냥꾼과 짝을 맺은 사람이군. 비키시오. 이건 내 형의 혼과 그자 사이의 일이오.\"")
t("HE2_o1", "Stand with {P} and fight", "与{P}并肩而战", "{P}와(과) 나란히 싸운다")
t("HE2_o2", "Let {P} speak to the grave", "让{P}在坟前开口", "{P}이(가) 무덤 앞에서 말하게 한다")
t("HE2_spoke", "{P} kneels at the grave and says the brother's name, and what happened, all of it. {Q} weeps, and tears the bounty in two.", "{P}跪在坟前，念出那位兄长的名字，讲出发生的一切，一字不落。{Q}哭了，把悬赏撕成了两半。", "{P}이(가) 무덤 앞에 무릎 꿇고 그 형의 이름과, 있었던 일을 남김없이 말한다. {Q}은(는) 울며 현상금을 둘로 찢는다.")
t("HE2_lost", "{Q}'s hired blades are too many. When you wake, {P} is gone - and so is the price on {P}'s head, claimed.", "{Q}雇来的刀手太多了。你醒来时，{P}已经不在了——那颗人头的赏金，也被人领走了。", "{Q}이(가) 고용한 칼잡이가 너무 많았다. 깨어 보니 {P}은(는) 없다 - {P}의 목값도, 누군가 받아 갔다.")
t("endHE_Together", "{P} cleans the old hunting knife that night, for the first time in years.\n{P}: \"If anyone else comes, we hunt them back. Together.\"", "那天夜里，{P}擦拭了那把多年未碰的旧猎刀。\n{P}：“要是还有人来，我们就反过来猎他们。一起。”", "그날 밤 {P}은(는) 몇 년 만에 처음으로 옛 사냥칼을 닦는다.\n{P}: \"누가 또 오면, 우리가 거꾸로 사냥하자. 함께.\"")
t("endHE_Buried", "The past stays buried. Some nights {P} wakes and listens at the window. You pretend to be asleep.", "过去一直埋着。有些夜里{P}会醒来，站在窗边听动静。你装作睡着了。", "과거는 묻힌 채로 남는다. 어떤 밤엔 {P}이(가) 깨어 창가에서 귀를 기울인다. 당신은 자는 척한다.")
t("endHE_Lost", "The house is quiet. The notice is gone from the board. Some debts are paid by the wrong person.", "屋里静悄悄的。榜上的告示也没了。有些债，是由不该还的人还的。", "집이 조용하다. 게시판의 고시도 사라졌다. 어떤 빚은 엉뚱한 사람이 갚는다.")
t("end_HE_Together", "Together", "同进退", "함께")
t("end_HE_Buried", "Past Buried", "旧事已埋", "묻힌 과거")
t("end_HE_Lost", "Lost", "失去", "잃음")

# ================================================================ HF The Price of a Name
t("name_HF", "The Price of a Name", "名字的价钱", "이름의 값")
t("task_HF0", "Someone knows who posted your anonymous bounties.", "有人知道你那些匿名悬赏是谁发的。", "누군가 당신의 익명 현상금 게시자를 안다.")
t("task_HF1", "Find who sold your secret.", "找出是谁卖了你的秘密。", "당신의 비밀을 판 자를 찾아라.")
t("task_HF2", "{B} wants more.", "{B}还想要更多。", "{B}이(가) 더 원한다.")
t("HF0_1", "A letter is slipped under your door, unsigned. Inside, the names of three people you put a price on - with your name beside each.", "门缝底下塞进来一封没有署名的信。里面是你悬赏过的三个人的名字——每个名字旁边都写着你的名字。", "문 밑으로 서명 없는 편지가 들어온다. 안에는 당신이 값을 매긴 세 사람의 이름이 있고 - 각각 옆에 당신의 이름이 적혀 있다.")
t("HF0_2", "{B} is waiting in the tea house across the street, as the letter said.\n{B}: \"Anonymous, the board promised you. The board's informants have mouths, and mouths have prices. Mine is reasonable.\"", "{B}按信上说的，在街对面的茶馆里等着。\n{B}：“悬赏榜答应过你匿名。可榜上的线人有嘴，嘴有价。我的价很公道。”", "{B}이(가) 편지에 적힌 대로 길 건너 찻집에서 기다리고 있다.\n{B}: \"게시판이 익명을 약속했지. 게시판의 정보원들에겐 입이 있고, 입에는 값이 있소. 내 값은 합리적이오.\"")
t("HF0_o1", "\"How much?\" ({0} spirit stones)", "“多少？”（{0}灵石）", "\"얼마요?\" (영석 {0})")
t("HF0_o2", "\"Who sold me?\"", "“谁出卖了我？”", "\"누가 날 팔았소?\"")
t("HF0_paid", "{B} weighs the purse and smiles.\n{B}: \"Pleasure doing business. We'll talk again.\"", "{B}掂了掂钱袋，笑了。\n{B}：“合作愉快。我们还会再谈的。”", "{B}이(가) 돈주머니를 가늠하며 웃는다.\n{B}: \"거래 즐거웠소. 또 얘기합시다.\"")
t("HF1_1", "The board's informants drink in a cellar under the clerk's office. One of them, {I}, drops a cup when you come in.", "悬赏榜的线人们在书吏衙门底下的地窖里喝酒。你一进去，其中一个叫{I}的就把杯子掉了。", "게시판의 정보원들은 서기 관아 밑 지하실에서 술을 마신다. 당신이 들어서자 그중 {I}이(가) 잔을 떨어뜨린다.")
t("HF1_2", "{I}: \"They'd have killed me! {B} knows where my mother lives. I only sold the names, I swear, nothing else!\"", "{I}：“他们会杀了我的！{B}知道我娘住在哪儿。我只卖了名字，我发誓，别的什么都没有！”", "{I}: \"안 그랬으면 날 죽였을 거예요! {B}은(는) 우리 어머니 사는 곳을 알아요. 이름만 팔았어요, 맹세해요, 다른 건 없어요!\"")
t("HF1_o1", "Silence the informant for good", "让这个线人永远闭嘴", "정보원의 입을 영원히 막는다")
t("HF1_o2", "Spare {I}", "饶了{I}", "{I}을(를) 살려 준다")
t("HF1_spared", "{I} weeps with relief.\n{I}: \"{B} keeps the only copy. I can't help you more than that. I'm sorry.\"", "{I}如释重负地哭了。\n{I}：“只有{B}手里有那份唯一的抄本。我只能帮到这儿。对不起。”", "{I}이(가) 안도하며 운다.\n{I}: \"유일한 사본은 {B}이(가) 갖고 있어요. 그 이상은 도울 수 없어요. 미안해요.\"")
t("HF2_1", "Another letter, another tea house.\n{B}: \"Prices go up. Everything goes up. Twice what you paid, or the board learns who you are.\"", "又一封信，又一间茶馆。\n{B}：“物价涨了。什么都涨。比上次多一倍，不然悬赏榜就知道你是谁了。”", "또 편지, 또 찻집.\n{B}: \"값은 오르는 법이오. 모든 게 오르지. 지난번의 두 배, 아니면 게시판이 당신이 누군지 알게 되오.\"")
t("HF2_o1", "Pay ({0} spirit stones)", "付钱（{0}灵石）", "낸다 (영석 {0})")
t("HF2_o2", "\"Post it, then.\"", "“那你就贴出去吧。”", "\"그럼 올려 보시오.\"")
t("endHF_Silenced", "The cellar is quiet. The names stop with {I}. Nobody at the board ever learns why that informant stopped coming to work.", "地窖里静悄悄的。名字到{I}为止了。悬赏榜上谁也不知道那个线人为什么再没来上工。", "지하실이 조용하다. 이름은 {I}에게서 멈췄다. 게시판의 누구도 그 정보원이 왜 더는 일하러 오지 않는지 알지 못한다.")
t("endHF_Bought", "{B} burns the copy in front of you, page by page, and pockets the stones.\n{B}: \"Silence is the only thing I sell that stays sold.\"", "{B}当着你的面一页页烧掉抄本，把灵石揣进怀里。\n{B}：“我卖的东西里，只有沉默是卖出去就不退的。”", "{B}이(가) 당신 앞에서 사본을 한 장씩 태우고 영석을 챙긴다.\n{B}: \"내가 파는 것 중에 팔고 나서 그대로인 건 침묵뿐이오.\"")
t("endHF_Exposed", "The next morning your name is on the board beside the three you posted on. Their families read it. So does everyone else.", "第二天早上，你的名字被贴在悬赏榜上，就在你悬赏过的那三个人旁边。他们的家人读到了。所有人都读到了。", "다음 날 아침, 당신이 현상금을 건 세 사람 옆에 당신의 이름이 게시판에 붙는다. 그들의 가족이 읽는다. 모두가 읽는다.")
t("end_HF_Silenced", "Silenced Informant", "灭口", "입막음")
t("end_HF_Bought", "Bought Silence", "买来的沉默", "산 침묵")
t("end_HF_Exposed", "Exposed", "身份败露", "폭로")

# ================================================================ HG The Hunter's Apprentice
t("name_HG", "The Hunter's Apprentice", "猎人的徒弟", "사냥꾼의 제자")
t("task_HG0", "A young cultivator begs to learn the hunter's trade.", "一个年轻修士求你教他猎人的手艺。", "젊은 수사가 사냥꾼의 기술을 배우게 해 달라고 조른다.")
t("task_HG1", "Take {A} on a hunt.", "带{A}去狩猎。", "{A}을(를) 사냥에 데려가라.")
t("task_HG2", "{A} goes too far.", "{A}做得太过了。", "{A}이(가) 선을 넘는다.")
t("task_HG3", "What {A} becomes.", "{A}会成为什么样的人。", "{A}이(가) 어떤 사람이 되는가.")
t("HG0_1", "{A} has been following you for three towns, badly. At the fourth, {A} gives up hiding.\n{A}: \"Teach me. I'll carry your bags. I'll carry you, if you're hurt. Please.\"", "{A}已经跟了你三座城了，跟得很差劲。到了第四座，{A}干脆不躲了。\n{A}：“教我吧。我给你背行李。你受伤了我背你。求你了。”", "{A}은(는) 세 마을째 당신을 서툴게 따라오고 있었다. 네 번째 마을에서 {A}은(는) 숨기를 포기한다.\n{A}: \"가르쳐 주세요. 짐을 들게요. 다치시면 업어 드릴게요. 제발요.\"")
t("HG0_o1", "\"Carry the bags, then.\"", "“那就背行李吧。”", "\"그럼 짐이나 들어라.\"")
t("HG0_o2", "\"Go home.\"", "“回家去。”", "\"집에 가라.\"")
t("HG0_no", "{A} stands in the road until you are out of sight.", "{A}站在路上，一直看到你走远。", "{A}은(는) 당신이 보이지 않을 때까지 길에 서 있다.")
t("HG1_1", "The first hunt: a beast with a small price on it. {A} checks the wind three times and steps on every twig.", "第一次狩猎：一头赏金不高的妖兽。{A}试了三次风向，还踩断了每一根树枝。", "첫 사냥: 현상금이 적은 요수. {A}은(는) 바람을 세 번이나 확인하고, 모든 나뭇가지를 밟는다.")
t("HG1_won", "{A} gets the last blow, and shakes for an hour after.\n{A}: \"I did it. We did it. Did you see? Can we do another?\"", "最后一击是{A}打的，之后抖了一个时辰。\n{A}：“我做到了。我们做到了。你看到了吗？还能再来一单吗？”", "마지막 일격은 {A}의 몫이었고, 그 뒤 한 시진 동안 떨었다.\n{A}: \"해냈어요. 우리가 해냈어요. 보셨어요? 한 건 더 해도 돼요?\"")
t("HG1_lost", "The beast escapes. {A} sulks for a month and then asks to try again.", "妖兽跑了。{A}闷闷不乐了一个月，然后又求着再试一次。", "요수가 달아난다. {A}은(는) 한 달 동안 시무룩하다가 다시 해 보자고 조른다.")
t("HG2_1", "News comes before {A} does: a farmer killed on a bounty that turned out to be a mistake. The hunter was young, and fast, and did not stop to ask.", "消息比{A}先到：一个农夫因一张弄错了的悬赏被杀。那猎人年轻，出手快，没停下来问一句。", "{A}보다 소식이 먼저 온다: 잘못된 것으로 밝혀진 현상금으로 농부 한 명이 죽었다. 사냥꾼은 젊고 빨랐으며, 멈춰서 묻지 않았다.")
t("HG2_2", "{A}: \"The bounty said he was a thief! It's not my fault the board was wrong. You'd have done the same.\"", "{A}：“悬赏上说他是贼！悬赏榜错了不怪我。换你也会这么做。”", "{A}: \"현상금엔 도둑이라고 적혀 있었어요! 게시판이 틀린 건 제 잘못이 아니에요. 스승님도 그렇게 하셨을 거예요.\"")
t("HG2_o1", "\"No. I'd have looked.\" Teach the lesson the hard way", "“不。我会先看清楚。”用狠办法教这一课", "\"아니. 나라면 살폈을 거다.\" 혹독하게 가르친다")
t("HG2_o2", "Cover for {A}", "替{A}遮掩", "{A}을(를) 감싸 준다")
t("HG2_o3", "Hand {A} over to the town", "把{A}交给城里", "{A}을(를) 마을에 넘긴다")
t("HG2_hard", "You do not hold back. When it is over, {A} sits in the dust for a long time, and then goes to the farmer's family alone.", "你没有手下留情。结束后，{A}在尘土里坐了很久，然后独自去了农夫家。", "당신은 봐주지 않는다. 끝난 뒤 {A}은(는) 오랫동안 먼지 속에 앉아 있다가, 홀로 농부의 가족을 찾아간다.")
t("HG2_covered", "You pay the family and the clerk. {A} thanks you, and does not seem sorry at all.", "你打点了农夫家和书吏。{A}向你道谢，看上去一点也不后悔。", "당신은 가족과 서기에게 돈을 쥐여 준다. {A}은(는) 고마워할 뿐, 전혀 미안해 보이지 않는다.")
t("endHG_Proud", "Years later a hunter with a careful eye and a quiet step brings you a jar of wine.\n{A}: \"I always look first now. Every time. I tell my own students why.\"", "多年后，一个眼神谨慎、脚步轻悄的猎人给你送来一坛酒。\n{A}：“我现在总是先看清楚。每一次。我也跟我的徒弟讲为什么。”", "몇 해 뒤, 신중한 눈과 조용한 발걸음을 가진 사냥꾼이 술 한 동이를 들고 온다.\n{A}: \"이제 저는 언제나 먼저 살펴요. 매번요. 제 제자들에게도 왜 그런지 말해 줘요.\"")
t("endHG_Fallen", "{A} leaves without a word one night, with your best knife. The next bounty that bears your name is in a hand you taught to write.", "某天夜里{A}不辞而别，带走了你最好的刀。下一张写着你名字的悬赏，笔迹是你教出来的。", "어느 밤 {A}은(는) 말없이 당신의 가장 좋은 칼을 가지고 떠난다. 다음에 당신의 이름이 적힌 현상금은, 당신이 글씨를 가르친 손으로 쓰여 있다.")
t("endHG_Buried", "The town is not merciful. You bury {A} yourself, at the edge of the woods where the first hunt was.", "城里没有手下留情。你亲手把{A}埋在了第一次狩猎的林子边上。", "마을은 자비롭지 않았다. 당신은 첫 사냥을 했던 숲 가장자리에 {A}을(를) 직접 묻는다.")
t("end_HG_Proud", "Proud Master", "严师之傲", "자랑스러운 스승")
t("end_HG_Fallen", "Fallen Apprentice", "堕落的徒弟", "타락한 제자")
t("end_HG_Buried", "Apprentice Buried", "葬徒", "묻힌 제자")

# ================================================================ HH Ghost on the Board
t("name_HH", "Ghost on the Board", "榜上幽影", "게시판의 유령")
t("task_HH0", "Your spirit sense keeps brushing against the same unknown hunter.", "你的神识一次次触到同一个不明猎人。", "당신의 신식이 같은 정체불명의 사냥꾼에 계속 닿는다.")
t("task_HH1", "Catch the ghost.", "抓住那个幽影。", "유령을 잡아라.")
t("task_HH2", "Hear why it never strikes.", "听它说为什么从不出手。", "왜 결코 치지 않는지 들어라.")
t("HH0_1", "Your spirit sense brushes against someone at the edge of its reach - and slides off, like a hand on wet glass. An unknown presence.", "你的神识在边缘触到了一个人——又滑开了，像手按在湿玻璃上。一个不明的存在。", "신식이 닿는 끝자락에서 누군가를 스친다 - 그리고 젖은 유리 위의 손처럼 미끄러진다. 정체불명의 존재.")
t("HH0_2", "Again. The same presence, the same distance. It is not closing in. It is keeping pace.", "又来了。同一个存在，同样的距离。它没有逼近。它在跟着你的步子。", "또다. 같은 존재, 같은 거리. 다가오지 않는다. 보조를 맞추고 있다.")
t("HH0_3", "A third time. At the bounty board the clerk tells you: every bounty on your head was taken, months ago, by the same hunter. Not one has ever been claimed.", "第三次了。悬赏榜的书吏告诉你：你头上的每一张悬赏，几个月前都被同一个猎人接了。没有一张被领过赏。", "세 번째다. 게시판의 서기가 말한다: 당신에게 걸린 모든 현상금을 몇 달 전 같은 사냥꾼이 맡았다고. 단 한 건도 청구된 적이 없다고.")
t("HH1_1", "You lay a trap: a false trail, a camp left burning, yourself in the dark with your breath held.", "你设了个圈套：一条假踪迹，一堆留着火的营地，你自己屏住呼吸躲在暗处。", "당신은 덫을 놓는다: 가짜 흔적, 불을 피워 둔 야영지, 숨을 죽이고 어둠 속에 숨은 자신.")
t("HH1_o1", "Spring it", "收网", "덫을 당긴다")
t("HH1_2", "The ghost steps into the firelight and lowers its hood: {G}, a face you have never seen.\n{G}: \"Good trap. Better than the last ones. I took every bounty on you so nobody else could.\"", "那幽影走进火光，摘下兜帽：{G}，一张你从没见过的脸。\n{G}：“好圈套。比之前那些强。我接下你身上的每一张悬赏，就是为了让别人接不了。”", "유령이 불빛 속으로 들어와 두건을 벗는다: {G}, 처음 보는 얼굴이다.\n{G}: \"좋은 덫이군. 지난번 것들보다 낫다. 네게 걸린 현상금을 내가 다 맡았지. 다른 누구도 못 맡게.\"")
t("HH2_1", "{G}: \"Someone who died owed you a life, and asked me to pay it for them. I promised. So I walk behind you, and I take the jobs, and I let them expire.\"", "{G}：“一个死去的人欠你一条命，托我替他还。我答应了。所以我跟在你身后，接下那些悬赏，然后让它们过期。”", "{G}: \"죽은 누군가가 네게 목숨 하나를 빚졌고, 내게 대신 갚아 달라고 부탁했지. 약속했다. 그래서 네 뒤를 걷고, 일을 맡고, 그냥 기한이 지나게 둔다.\"")
t("HH2_o1", "\"Then walk beside me instead.\"", "“那就改走在我身边吧。”", "\"그럼 뒤 말고 곁에서 걸어라.\"")
t("HH2_o2", "\"The debt is paid. Go and live.\"", "“这笔债清了。去过你自己的日子吧。”", "\"빚은 갚았다. 가서 살아라.\"")
t("HH2_o3", "\"I don't need a guardian.\" Draw", "“我不需要守护者。”拔剑", "\"수호자는 필요 없다.\" 검을 뽑는다")
t("HH2_lost", "{G} disarms you without effort and walks back into the dark.\n{G}: \"I'll still be behind you. A promise is a promise.\"", "{G}毫不费力地缴了你的兵器，走回黑暗中。\n{G}：“我还是会跟在你身后。答应了就是答应了。”", "{G}은(는) 힘들이지 않고 당신의 무기를 빼앗고 어둠 속으로 돌아간다.\n{G}: \"그래도 네 뒤에 있을 거다. 약속은 약속이니까.\"")
t("endHH_Guardian", "From then on, when a hunter comes for you, a second shadow steps out of the trees beside yours.", "从那以后，每当有猎人来找你，林子里总会有第二道影子站到你身旁。", "그 뒤로, 사냥꾼이 당신을 찾아올 때면 숲에서 두 번째 그림자가 걸어 나와 당신 곁에 선다.")
t("endHH_DebtPaid", "{G} hands the bounties back to the clerk, every one, and leaves town by the east road. Your spirit sense never brushes against that presence again.", "{G}把悬赏一张不落地还给书吏，从东边的路出了城。你的神识再也没有触到过那个存在。", "{G}은(는) 현상금을 한 장도 빠짐없이 서기에게 돌려주고 동쪽 길로 마을을 떠난다. 당신의 신식은 다시는 그 존재에 닿지 않는다.")
t("endHH_LastHunt", "{G} falls without a sound, the way ghosts do. The bounties on you are open again, and the board is full of hunters who never made promises.", "{G}无声地倒下，就像幽影那样。你身上的悬赏又空出来了，悬赏榜前挤满了从不许诺的猎人。", "{G}은(는) 유령답게 소리 없이 쓰러진다. 당신의 현상금은 다시 열렸고, 게시판 앞엔 약속 같은 건 해 본 적 없는 사냥꾼들로 가득하다.")
t("end_HH_Guardian", "Guardian Shadow", "守护之影", "수호의 그림자")
t("end_HH_DebtPaid", "Debt Paid", "了债", "갚은 빚")
t("end_HH_LastHunt", "The Last Hunt", "最后的猎杀", "마지막 사냥")


# ================================================================ generation
if __name__ == "__main__":
    import glob, json, os, re
    import opencc
    cc = opencc.OpenCC("s2t")
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    conf = os.path.join(root, "3161035078", "ModProject", "ModConf")
    ids = "|".join(LINES)
    mine = lambda k: re.match(rf"^story_(name_({ids})$|task_({ids})\d|({ids})\d|({ids})_|end_({ids})_|end({ids})_)", k) is not None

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

    def save(p, d, bom, crlf):
        """Writes the list: the text of the file is kept up to its first entry changed or removed (its own formatting,
        a small diff); the entries from there on are written again, tab indented (as storylines-late.py)."""
        raw = open(p, "rb").read().decode("utf-8-sig")
        old = json.loads(raw)
        j = 0
        while j < len(old) and j < len(d) and d[j] == old[j]: j += 1
        if j == len(old) == len(d): return
        nl = "\r\n" if crlf else "\n"
        body = ("," + nl).join("\t" + json.dumps(x, ensure_ascii=False, indent="\t").replace("\n", nl + "\t") for x in d[j:])
        if j < len(old):
            head = raw[:starts(raw)[j]].rstrip()
            head = head[:-1].rstrip() if head.endswith(",") else head
        else:
            head = raw[:raw.rstrip().rfind("]")].rstrip()
        sep = "" if head.endswith("[") else ","
        raw = head + (sep + nl + body if body else "") + nl + "]" + nl
        json.loads(raw)
        open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + raw.encode("utf-8"))

    keys = {"story_" + k: v for k, v in T.items()}
    keys.update({f"story_task_desc_{l}": ("{0}",) * 3 for l in LINES})
    p = os.path.join(conf, "story_localText.json")
    d, bom, crlf = load(p)
    BLOCK = -1000024000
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
    save(p, d, bom, crlf)
    for f in glob.glob(os.path.join(conf, "*", "story_localText.json")):
        dd, b2, c2 = load(f)
        n0 = len(dd)
        dd = [x for x in dd if not mine(x["key"]) or x["key"] in keys]
        if len(dd) != n0: save(f, dd, b2, c2)

    # quests: StoryEvent.TaskId = 444447011 + the index of the line (A..X 0..23, then HA..HH)
    order = list("ABCDEFGHIJKLMNOPQRSTUVWX") + list(LINES)
    p = os.path.join(conf, "story_taskBase.json")
    d, bom, crlf = load(p)
    tmpl = next(x for x in d if x["id"] == "444447011")
    for l in LINES:
        tid = str(444447011 + order.index(l))
        e = dict(tmpl); e.update({"id": tid, "name": f"story_name_{l}", "desc": f"story_task_desc_{l}", "positionID": tmpl.get("positionID", "0")})
        if any(x["id"] == tid for x in d): d = [e if x["id"] == tid else x for x in d]
        else: d.append(e)
    save(p, d, bom, crlf)
    p = os.path.join(conf, "story_task104.json")
    d, bom, crlf = load(p)
    for l in LINES:
        tid = str(444447011 + order.index(l))
        e = {"id": tid, "requireNumber": str(ACTS[l])}
        if any(x["id"] == tid for x in d): d = [e if x["id"] == tid else x for x in d]
        else: d.append(e)
    save(p, d, bom, crlf)

    for l, (fname, title, note) in LINES.items():
        M = [f"# Line {l} — \"{title}\" ({note})", "",
             "Dialogue of the line (6.6.2; generated by `scripts/content/storylines-hunters.py` with its texts: edit the script, not this page).",
             "Design: `../11-Bounty-Hunters-Draft.md` section 6; conventions: `00-Conventions.md`. Code: "
             f"`ModMain/Story/Lines/Line{l}_*.cs`.", ""]
        for k, (en, ch, kr) in T.items():
            if re.match(rf"^(name_|task_){l}$|^task_{l}\d|^{l}\d|^{l}_|^end_{l}_|^end{l}_", k):
                M.append(f"- `{k}`: " + en.replace("\n", " / "))
        open(os.path.join(root, "docs", "Taoist", "Storylines", fname), "w", encoding="utf-8", newline="\n").write("\n".join(M) + "\n")
    print(f"{len(T)} texts, {len(LINES)} lines")
