/** Verses shown in the app. Each has its source so it can be checked. */

export type Verse = {
  id: string;
  source: string;
  sanskrit: string;
  meaning: string; // plain English
  forStudy: string; // what it means at the desk today
};

/** Shown before a session starts, one per day. */
export const UPANISHAD_SHLOKAS: Verse[] = [
  {
    id: "saha-navavatu",
    source: "Taittiriya Upanishad, Shanti Mantra",
    sanskrit: "ॐ सह नाववतु। सह नौ भुनक्तु। सह वीर्यं करवावहै।\nतेजस्वि नावधीतमस्तु मा विद्विषावहै॥ ॐ शान्तिः शान्तिः शान्तिः॥",
    meaning: "May we both be protected. May we both be nourished. May we work together with energy. May our study be bright, and may we not quarrel.",
    forStudy: "The prayer a student and teacher said together before a lesson. Today the teacher is your tutor and your two notebooks.",
  },
  {
    id: "uttishthata",
    source: "Katha Upanishad 1.3.14",
    sanskrit: "उत्तिष्ठत जाग्रत प्राप्य वरान्निबोधत।\nक्षुरस्य धारा निशिता दुरत्यया दुर्गं पथस्तत्कवयो वदन्ति॥",
    meaning: "Arise, awake, and learn by going to the wise. The path is as sharp as a razor's edge, hard to cross, say the seers.",
    forStudy: "Hard chapters are the razor's edge. Go slowly, ask, and keep walking.",
  },
  {
    id: "shreyas-preyas",
    source: "Katha Upanishad 1.2.2",
    sanskrit: "श्रेयश्च प्रेयश्च मनुष्यमेतस्तौ सम्परीत्य विविनक्ति धीरः।\nश्रेयो हि धीरोऽभि प्रेयसो वृणीते प्रेयो मन्दो योगक्षेमाद्वृणीते॥",
    meaning: "The good and the pleasant both come to a person. The wise one examines them and chooses the good over the pleasant. The foolish one picks the pleasant for comfort.",
    forStudy: "The phone is the pleasant. This session is the good. You already chose by sitting down.",
  },
  {
    id: "satyam-vada",
    source: "Taittiriya Upanishad 1.11.1",
    sanskrit: "सत्यं वद। धर्मं चर। स्वाध्यायान्मा प्रमदः।",
    meaning: "Speak the truth. Follow dharma. Never neglect your own study.",
    forStudy: "The teacher's last advice to a graduating student. Write honestly in your notebooks, even when you got it wrong.",
  },
  {
    id: "asato-ma",
    source: "Brihadaranyaka Upanishad 1.3.28",
    sanskrit: "असतो मा सद्गमय। तमसो मा ज्योतिर्गमय। मृत्योर्मा अमृतं गमय॥",
    meaning: "Lead me from the unreal to the real. Lead me from darkness to light. Lead me from death to immortality.",
    forStudy: "Every chapter you finish turns one more dark corner of the syllabus into light.",
  },
  {
    id: "atmanam-rathinam",
    source: "Katha Upanishad 1.3.3",
    sanskrit: "आत्मानं रथिनं विद्धि शरीरं रथमेव तु।\nबुद्धिं तु सारथिं विद्धि मनः प्रग्रहमेव च॥",
    meaning: "Know the self as the rider, the body as the chariot, the intellect as the charioteer and the mind as the reins.",
    forStudy: "Your mind is the reins. When it pulls towards distraction, the intellect holds it back on the road.",
  },
  {
    id: "satyameva-jayate",
    source: "Mundaka Upanishad 3.1.6",
    sanskrit: "सत्यमेव जयते नानृतं सत्येन पन्था विततो देवयानः।",
    meaning: "Truth alone wins, not falsehood. By truth the divine path is laid out.",
    forStudy: "Real understanding wins in the exam hall. Rote tricks fall apart under a twisted question.",
  },
  {
    id: "dve-vidye",
    source: "Mundaka Upanishad 1.1.4",
    sanskrit: "द्वे विद्ये वेदितव्ये इति ह स्म यद्ब्रह्मविदो वदन्ति परा चैवापरा च॥",
    meaning: "There are two kinds of knowledge to be known, the higher and the lower, so say the knowers of Brahman.",
    forStudy: "School subjects are the lower knowledge, and they still deserve full respect. Learn them well.",
  },
  {
    id: "isha-vasyam",
    source: "Isha Upanishad 1",
    sanskrit: "ईशा वास्यमिदं सर्वं यत्किञ्च जगत्यां जगत्।\nतेन त्यक्तेन भुञ्जीथा मा गृधः कस्यस्विद्धनम्॥",
    meaning: "All this, whatever moves in the world, is pervaded by the Lord. Enjoy it by letting go, and do not covet anyone's wealth.",
    forStudy: "Do not compare your marks with anyone. Study what is yours to study.",
  },
];

/** Shown during a focus session, rotating. */
export const GITA_VERSES: Verse[] = [
  {
    id: "2.47",
    source: "Bhagavad Gita 2.47",
    sanskrit: "कर्मण्येवाधिकारस्ते मा फलेषु कदाचन।\nमा कर्मफलहेतुर्भूर्मा ते सङ्गोऽस्त्वकर्मणि॥",
    meaning: "Your right is to the work alone, never to its fruits. Do not work for the fruit, and do not cling to doing nothing.",
    forStudy: "Forget the marks for now. Solve this question as well as you can.",
  },
  {
    id: "6.26",
    source: "Bhagavad Gita 6.26",
    sanskrit: "यतो यतो निश्चरति मनश्चञ्चलमस्थिरम्।\nततस्ततो नियम्यैतदात्मन्येव वशं नयेत्॥",
    meaning: "Wherever the restless, unsteady mind wanders, bring it back from there and place it under the self's control.",
    forStudy: "Drifted off? That is normal. Notice it and come back to the page. Each return makes focus stronger.",
  },
  {
    id: "6.35",
    source: "Bhagavad Gita 6.35",
    sanskrit: "असंशयं महाबाहो मनो दुर्निग्रहं चलम्।\nअभ्यासेन तु कौन्तेय वैराग्येण च गृह्यते॥",
    meaning: "No doubt the mind is restless and hard to control. But by practice and detachment it is held, O son of Kunti.",
    forStudy: "Abhyās is practice. That is what this app is named after, and that is what this hour is.",
  },
  {
    id: "6.5",
    source: "Bhagavad Gita 6.5",
    sanskrit: "उद्धरेदात्मनात्मानं नात्मानमवसादयेत्।\nआत्मैव ह्यात्मनो बन्धुरात्मैव रिपुरात्मनः॥",
    meaning: "Lift yourself by yourself, do not let yourself sink. You alone are your own friend, and you alone are your own enemy.",
    forStudy: "Nobody else can write your board exam. Be your own friend today.",
  },
  {
    id: "2.48",
    source: "Bhagavad Gita 2.48",
    sanskrit: "योगस्थः कुरु कर्माणि सङ्गं त्यक्त्वा धनञ्जय।\nसिद्ध्यसिद्ध्योः समो भूत्वा समत्वं योग उच्यते॥",
    meaning: "Steady in yoga, do your work, giving up attachment. Be even-minded in success and failure. Evenness of mind is called yoga.",
    forStudy: "Got one wrong? Same calm. Got one right? Same calm. Next question.",
  },
  {
    id: "2.50",
    source: "Bhagavad Gita 2.50",
    sanskrit: "बुद्धियुक्तो जहातीह उभे सुकृतदुष्कृते।\nतस्माद्योगाय युज्यस्व योगः कर्मसु कौशलम्॥",
    meaning: "One with a steady intellect lets go of both good and bad results here. So devote yourself to yoga. Yoga is skill in action.",
    forStudy: "Skill in action: neat steps, the right units, the diagram labelled. That is where marks live.",
  },
  {
    id: "4.38",
    source: "Bhagavad Gita 4.38",
    sanskrit: "न हि ज्ञानेन सदृशं पवित्रमिह विद्यते।\nतत्स्वयं योगसंसिद्धः कालेनात्मनि विन्दति॥",
    meaning: "There is nothing as purifying as knowledge in this world. One perfected in yoga finds it within, in time.",
    forStudy: "Understanding comes in time. Today's confusion is tomorrow's easy question.",
  },
  {
    id: "4.39",
    source: "Bhagavad Gita 4.39",
    sanskrit: "श्रद्धावाँल्लभते ज्ञानं तत्परः संयतेन्द्रियः।\nज्ञानं लब्ध्वा परां शान्तिमचिरेणाधिगच्छति॥",
    meaning: "One with faith, devoted and with senses controlled, gains knowledge. Having gained it, one soon reaches supreme peace.",
    forStudy: "Trust the process: read, note, solve, revise. Peace before the exam comes from that.",
  },
  {
    id: "6.17",
    source: "Bhagavad Gita 6.17",
    sanskrit: "युक्ताहारविहारस्य युक्तचेष्टस्य कर्मसु।\nयुक्तस्वप्नावबोधस्य योगो भवति दुःखहा॥",
    meaning: "For one who is moderate in food and recreation, balanced in work, and regular in sleep and waking, yoga removes sorrow.",
    forStudy: "Breaks, meals and sleep are part of the plan, not a reward. Take them on time.",
  },
  {
    id: "3.8",
    source: "Bhagavad Gita 3.8",
    sanskrit: "नियतं कुरु कर्म त्वं कर्म ज्यायो ह्यकर्मणः।\nशरीरयात्रापि च ते न प्रसिद्ध्येदकर्मणः॥",
    meaning: "Do your prescribed work, for action is better than inaction. Even the body cannot be maintained without action.",
    forStudy: "One small question done beats ten planned. Start.",
  },
  {
    id: "2.40",
    source: "Bhagavad Gita 2.40",
    sanskrit: "नेहाभिक्रमनाशोऽस्ति प्रत्यवायो न विद्यते।\nस्वल्पमप्यस्य धर्मस्य त्रायते महतो भयात्॥",
    meaning: "On this path no effort is lost and no harm is done. Even a little of this practice protects from great fear.",
    forStudy: "Every session counts, even a short one. Nothing you learn today is wasted.",
  },
  {
    id: "6.40",
    source: "Bhagavad Gita 6.40",
    sanskrit: "पार्थ नैवेह नामुत्र विनाशस्तस्य विद्यते।\nन हि कल्याणकृत्कश्चिद्दुर्गतिं तात गच्छति॥",
    meaning: "O Partha, such a person is never destroyed, neither here nor hereafter. One who does good never comes to a bad end, my dear.",
    forStudy: "Honest effort never ends badly. Keep at it.",
  },
  {
    id: "2.14",
    source: "Bhagavad Gita 2.14",
    sanskrit: "मात्रास्पर्शास्तु कौन्तेय शीतोष्णसुखदुःखदाः।\nआगमापायिनोऽनित्यास्तांस्तितिक्षस्व भारत॥",
    meaning: "Contact with the senses brings cold and heat, pleasure and pain. They come and go and do not last. Endure them, O Bharata.",
    forStudy: "Tired, bored, sleepy? It passes. Sit through it for ten more minutes.",
  },
  {
    id: "2.3",
    source: "Bhagavad Gita 2.3",
    sanskrit: "क्लैब्यं मा स्म गमः पार्थ नैतत्त्वय्युपपद्यते।\nक्षुद्रं हृदयदौर्बल्यं त्यक्त्वोत्तिष्ठ परन्तप॥",
    meaning: "Do not give in to weakness, O Partha. It does not suit you. Cast off this petty faint-heartedness and stand up, O scorcher of foes.",
    forStudy: "A hard chapter is not a reason to stop. Stand up to it.",
  },
];

/** Meal break verse. */
export const MEAL_VERSE: Verse = {
  id: "annam-brahma",
  source: "Taittiriya Upanishad 3.2.1",
  sanskrit: "अन्नं ब्रह्मेति व्यजानात्।",
  meaning: "He understood that food is Brahman.",
  forStudy: "Eat slowly and away from the screen. Food is fuel for the next session.",
};

export const DEFAULT_PLEDGE =
  "For this session I keep my phone away. I give full attention to one question at a time. " +
  "I write honestly in both notebooks, including what I got wrong. " +
  "I take breaks only when they are due, and I come back on time.";

/** Encouragement shown at focus milestones (minutes into a session). */
export const CHEERS: { atMinute: number; text: string }[] = [
  { atMinute: 0, text: "Shuru ho gaya. One question at a time." },
  { atMinute: 15, text: "15 minutes in. The hardest part, starting, is done." },
  { atMinute: 30, text: "Half an hour of real work. That is more than most people manage today." },
  { atMinute: 45, text: "45 minutes. Check your Notes copy: is the heading on the right page?" },
  { atMinute: 60, text: "One hour. Stretch your shoulders, sip water, keep going." },
  { atMinute: 75, text: "75 minutes. Your focus is a muscle, and it is getting stronger." },
  { atMinute: 90, text: "90 minutes. Thirty more and the break is yours." },
  { atMinute: 105, text: "Last stretch. Finish the question you are on, properly." },
  { atMinute: 120, text: "Two hours done. Photo of your notebook, then the break." },
];
