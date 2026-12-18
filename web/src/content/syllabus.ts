/**
 * ICSE Class X (examination year 2027) subjects, chapters and topics.
 *
 * Sources:
 * - Exam dates: CISCE "ICSE Year 2027 Examination Timetable" (10 Nov 2026), cisce.org.
 * - English Literature and Hindi texts: CISCE "ICSE 2027 Appendix I: List of Prescribed Books".
 * - Other chapters: CISCE ICSE Class X syllabus as used by the standard Selina / ML Aggarwal
 *   textbooks. Entries with a `caveat` should be checked against the school's syllabus copy.
 * The guardian can rename, disable or add chapters from Admin → Syllabus.
 */

export type SeedChapter = {
  title: string;
  section?: string;
  topics: string[];
  pages?: number; // pages reserved in the Notes notebook (default 4)
  caveat?: string;
};

export type SeedSubject = {
  id: string;
  name: string;
  paper: string;
  examAt: string; // ISO, IST
  examMinutes: number;
  chapters: SeedChapter[];
};

const at = (date: string, time = "10:15") => `${date}T${time}:00+05:30`;

export const SYLLABUS: SeedSubject[] = [
  {
    id: "eng1",
    name: "English Language",
    paper: "ENGLISH Paper 1",
    examAt: at("2027-02-15"),
    examMinutes: 120,
    chapters: [
      { title: "Composition (Essay)", topics: ["Narrative", "Descriptive", "Argumentative", "Picture composition", "Short story"], pages: 4 },
      { title: "Letter Writing", topics: ["Formal letter", "Informal letter", "Format and tone"], pages: 2 },
      { title: "Notice and Email", topics: ["Notice format", "Email format", "Word limits"], pages: 2 },
      { title: "Comprehension and Summary", topics: ["Unseen passage", "Word meanings in context", "Inference questions", "Summary writing"], pages: 2 },
      {
        title: "Grammar",
        topics: ["Tenses", "Prepositions", "Phrasal verbs", "Active and passive voice", "Direct and indirect speech", "Joining sentences", "Transformation of sentences", "Articles and determiners", "Subject-verb agreement"],
        pages: 6,
      },
    ],
  },
  {
    id: "eng2",
    name: "Literature in English",
    paper: "ENGLISH Paper 2",
    examAt: at("2027-02-18"),
    examMinutes: 120,
    chapters: [
      { section: "Drama: Julius Caesar", title: "Julius Caesar, Act III", topics: ["Scene 1: assassination", "Scene 2: Brutus's and Antony's speeches", "Scene 3: Cinna the poet", "Character: Antony", "Character: Brutus"] },
      { section: "Drama: Julius Caesar", title: "Julius Caesar, Act IV", topics: ["Scene 1: the triumvirate", "Scene 2-3: quarrel of Brutus and Cassius", "Portia's death", "Caesar's ghost"] },
      { section: "Drama: Julius Caesar", title: "Julius Caesar, Act V", topics: ["Parley at Philippi", "Death of Cassius", "Death of Brutus", "Themes: honour, ambition, fate"] },
      { section: "Treasure Chest: Prose", title: "With the Photographer (Stephen Leacock)", topics: ["Plot", "Humour and satire", "Character of the narrator"], pages: 2 },
      { section: "Treasure Chest: Prose", title: "The Elevator (William Sleator)", topics: ["Plot", "Martin's fear", "Supernatural elements"], pages: 2 },
      { section: "Treasure Chest: Prose", title: "The Girl Who Can (Ama Ata Aidoo)", topics: ["Plot", "Adjoa and Nana", "Gender and ability"], pages: 2 },
      { section: "Treasure Chest: Prose", title: "The Pedestrian (Ray Bradbury)", topics: ["Plot", "Setting: 2053 AD", "Technology and isolation"], pages: 2 },
      { section: "Treasure Chest: Prose", title: "The Last Lesson (Alphonse Daudet)", topics: ["Plot", "M. Hamel", "Language and identity"], pages: 2 },
      { section: "Treasure Chest: Poetry", title: "Haunted Houses (H.W. Longfellow)", topics: ["Central idea", "Imagery", "Figures of speech"], pages: 2 },
      { section: "Treasure Chest: Poetry", title: "The Glove and the Lions (Leigh Hunt)", topics: ["Story of the poem", "De Lorge's response", "Theme: love and vanity"], pages: 2 },
      { section: "Treasure Chest: Poetry", title: "When Great Trees Fall (Maya Angelou)", topics: ["Central idea", "Extended metaphor", "Grief and healing"], pages: 2 },
      { section: "Treasure Chest: Poetry", title: "A Considerable Speck (Robert Frost)", topics: ["The mite", "Mind and life", "Tone and irony"], pages: 2 },
      { section: "Treasure Chest: Poetry", title: "The Power of Music (Sukumar Ray)", topics: ["Bhishmalochan's singing", "Humour", "Effect on others"], pages: 2 },
    ],
  },
  {
    id: "math",
    name: "Mathematics",
    paper: "Mathematics",
    examAt: at("2027-02-22"),
    examMinutes: 180,
    chapters: [
      { section: "Commercial Mathematics", title: "Goods and Services Tax (GST)", topics: ["CGST, SGST, IGST", "Input tax credit", "Tax invoice", "Computation across a supply chain"] },
      { section: "Commercial Mathematics", title: "Banking (Recurring Deposit Accounts)", topics: ["Interest on RD", "Maturity value", "Finding the instalment or time"] },
      { section: "Commercial Mathematics", title: "Shares and Dividends", topics: ["Face value and market value", "Dividend and rate of dividend", "Return on investment", "Buying and selling shares"] },
      { section: "Algebra", title: "Linear Inequations", topics: ["Solving in one variable", "Replacement set and solution set", "Representation on the number line"] },
      { section: "Algebra", title: "Quadratic Equations", topics: ["Solving by factorisation", "Quadratic formula", "Nature of roots", "Word problems"], pages: 6 },
      { section: "Algebra", title: "Ratio and Proportion", topics: ["Properties of proportion", "Componendo and dividendo", "Continued proportion", "Mean proportional"] },
      { section: "Algebra", title: "Remainder and Factor Theorems", topics: ["Remainder theorem", "Factor theorem", "Factorising cubic polynomials"] },
      { section: "Algebra", title: "Matrices", topics: ["Order and types", "Addition and subtraction", "Multiplication of matrices", "Identity matrix"] },
      { section: "Algebra", title: "Arithmetic Progression", topics: ["nth term", "Sum of n terms", "Word problems"] },
      { section: "Algebra", title: "Geometric Progression", topics: ["nth term", "Sum of n terms", "Word problems"] },
      { section: "Coordinate Geometry", title: "Reflection", topics: ["Reflection in the axes", "Reflection in the origin", "Reflection in x = a and y = a", "Invariant points"] },
      { section: "Coordinate Geometry", title: "Section and Mid-point Formula", topics: ["Section formula", "Mid-point formula", "Centroid of a triangle"] },
      { section: "Coordinate Geometry", title: "Equation of a Straight Line", topics: ["Slope and inclination", "y = mx + c", "Two-point form", "Parallel and perpendicular lines"], pages: 6 },
      { section: "Geometry", title: "Similarity", topics: ["Similar triangles (AA, SAS, SSS)", "Areas of similar triangles", "Maps and models"] },
      { section: "Geometry", title: "Loci", topics: ["Locus theorems", "Constructions using loci"] },
      { section: "Geometry", title: "Circles", topics: ["Chord properties", "Angle properties", "Cyclic quadrilaterals"], pages: 6 },
      { section: "Geometry", title: "Tangents and Intersecting Chords", topics: ["Tangent properties", "Alternate segment theorem", "Intersecting chords and secants"] },
      { section: "Geometry", title: "Constructions", topics: ["Tangents to a circle", "Circumscribed circle", "Inscribed circle", "Regular hexagon"] },
      { section: "Mensuration", title: "Cylinder, Cone and Sphere", topics: ["Surface area", "Volume", "Combined solids", "Melting and recasting"], pages: 6 },
      { section: "Trigonometry", title: "Trigonometric Identities", topics: ["Basic identities", "Proving identities", "Complementary angles"] },
      { section: "Trigonometry", title: "Heights and Distances", topics: ["Angle of elevation", "Angle of depression", "Two-observer problems"] },
      { section: "Statistics", title: "Graphical Representation", topics: ["Histogram", "Ogive (cumulative frequency curve)", "Reading median and quartiles from an ogive"] },
      { section: "Statistics", title: "Measures of Central Tendency", topics: ["Mean (direct, short-cut, step deviation)", "Median", "Quartiles", "Mode"] },
      { section: "Probability", title: "Probability", topics: ["Random experiments", "Sample space and events", "Coins, dice and cards"] },
    ],
  },
  {
    id: "hcg1",
    name: "History & Civics",
    paper: "H.C.G. Paper 1",
    examAt: at("2027-02-26"),
    examMinutes: 120,
    chapters: [
      { section: "Civics", title: "The Union Parliament", topics: ["Lok Sabha", "Rajya Sabha", "Sessions, quorum and question hour", "Powers of Parliament", "Speaker"] },
      { section: "Civics", title: "The President and the Vice-President", topics: ["Election", "Powers of the President", "Emergency powers", "Vice-President"] },
      { section: "Civics", title: "The Prime Minister and the Council of Ministers", topics: ["Appointment", "Powers of the Prime Minister", "Cabinet", "Collective responsibility"] },
      { section: "Civics", title: "The Supreme Court", topics: ["Composition", "Jurisdiction", "Judicial review", "Independence of the judiciary"] },
      { section: "Civics", title: "The High Courts and Subordinate Courts", topics: ["High Court jurisdiction", "District courts", "Lok Adalats"] },
      { section: "History", title: "The First War of Independence, 1857", topics: ["Causes", "Spread", "Consequences"] },
      { section: "History", title: "Growth of Nationalism", topics: ["Factors", "Early political associations", "Founding of the Indian National Congress"] },
      { section: "History", title: "First Phase of the Indian National Movement (1885–1907)", topics: ["The Early Nationalists", "Methods and achievements", "Dadabhai Naoroji, Gokhale, Surendranath Banerjee"] },
      { section: "History", title: "Second Phase of the Indian National Movement (1905–1916)", topics: ["Partition of Bengal", "Swadeshi movement", "The Assertive Nationalists", "Muslim League", "Lucknow Pact"] },
      { section: "History", title: "Mahatma Gandhi and the National Movement", topics: ["Non-Cooperation Movement", "Civil Disobedience Movement", "Quit India Movement"] },
      { section: "History", title: "Forward Bloc and the INA", topics: ["Subhas Chandra Bose", "Forward Bloc", "Indian National Army"] },
      { section: "History", title: "Independence and Partition of India", topics: ["Cabinet Mission", "Mountbatten Plan", "Indian Independence Act 1947"] },
      { section: "History", title: "The First World War", topics: ["Causes", "Consequences", "Treaty of Versailles"] },
      { section: "History", title: "Rise of Dictatorships", topics: ["Fascism in Italy", "Nazism in Germany"] },
      { section: "History", title: "The Second World War", topics: ["Causes", "Consequences"] },
      { section: "History", title: "The United Nations", topics: ["Objectives and principles", "General Assembly", "Security Council", "International Court of Justice"] },
      { section: "History", title: "Major Agencies of the United Nations", topics: ["UNICEF", "WHO", "UNESCO"] },
      { section: "History", title: "The Non-Aligned Movement", topics: ["Meaning and objectives", "Role of Nehru", "Founding leaders"], pages: 2 },
    ],
  },
  {
    id: "hcg2",
    name: "Geography",
    paper: "H.C.G. Paper 2",
    examAt: at("2027-03-01"),
    examMinutes: 120,
    chapters: [
      { section: "Map work", title: "Interpretation of Topographical Maps", topics: ["Grid references", "Contours and relief", "Settlements and drainage", "Scale and distance", "Conventional signs"], pages: 6 },
      { section: "Map work", title: "Map of India", topics: ["Mountains and plateaus", "Rivers", "Cities and ports", "Winds and rainfall", "Soils and minerals on the map"] },
      { title: "Location, Extent and Physical Features of India", topics: ["Location and extent", "Physical divisions"], pages: 2 },
      { title: "Climate of India", topics: ["Monsoon mechanism", "Seasons", "Rainfall distribution", "Factors affecting climate"] },
      { title: "Soil Resources", topics: ["Alluvial, black, red and laterite soils", "Soil erosion", "Soil conservation"] },
      { title: "Natural Vegetation", topics: ["Types of forests", "Importance of forests", "Conservation"] },
      { title: "Water Resources", topics: ["Irrigation methods", "Rainwater harvesting", "Multipurpose projects"] },
      { title: "Mineral and Energy Resources", topics: ["Iron ore, manganese, bauxite", "Coal and petroleum", "Hydel and nuclear power", "Non-conventional energy"] },
      { section: "Agriculture", title: "Agriculture in India", topics: ["Types of farming", "Cropping seasons", "Problems and reforms"] },
      { section: "Agriculture", title: "Food Crops", topics: ["Rice", "Wheat", "Millets", "Pulses"] },
      { section: "Agriculture", title: "Cash, Fibre and Beverage Crops", topics: ["Sugarcane", "Oilseeds", "Cotton", "Jute", "Tea", "Coffee"] },
      { section: "Industries", title: "Agro-based Industries", topics: ["Sugar industry", "Cotton textile industry", "Silk and woollen textiles"] },
      { section: "Industries", title: "Mineral-based Industries", topics: ["Iron and steel", "Petrochemicals", "Electronics and heavy engineering"] },
      { title: "Transport", topics: ["Roadways", "Railways", "Airways", "Waterways"] },
      { title: "Waste Management", topics: ["Types of waste", "Effects of waste", "Disposal and reuse"] },
    ],
  },
  {
    id: "hindi",
    name: "Hindi",
    paper: "Hindi",
    examAt: at("2027-03-04"),
    examMinutes: 180,
    chapters: [
      { section: "भाषा (Language)", title: "निबंध लेखन (Essay)", topics: ["वर्णनात्मक", "विचारात्मक", "कहानी लेखन", "चित्र वर्णन"], pages: 2 },
      { section: "भाषा (Language)", title: "पत्र लेखन (Letter)", topics: ["औपचारिक पत्र", "अनौपचारिक पत्र"], pages: 2 },
      { section: "भाषा (Language)", title: "अपठित गद्यांश (Unseen passage)", topics: ["प्रश्नोत्तर", "शीर्षक"], pages: 2 },
      { section: "भाषा (Language)", title: "व्याकरण (Grammar)", topics: ["भाववाचक संज्ञा", "विशेषण", "पर्यायवाची", "विलोम", "अनेक शब्दों के लिए एक शब्द", "मुहावरे", "वाक्य शुद्धि", "वाक्य परिवर्तन"], pages: 6 },
      { section: "साहित्य सागर: कहानी", title: "बड़े घर की बेटी (प्रेमचंद)", topics: ["कथानक", "आनंदी का चरित्र", "उद्देश्य"], pages: 2 },
      { section: "साहित्य सागर: कहानी", title: "संदेह (जयशंकर प्रसाद)", topics: ["कथानक", "पात्र", "उद्देश्य"], pages: 2 },
      { section: "साहित्य सागर: कहानी", title: "भीड़ में खोया आदमी (लीलाधर शर्मा पर्वतीय)", topics: ["कथानक", "जनसंख्या की समस्या", "उद्देश्य"], pages: 2 },
      { section: "साहित्य सागर: कहानी", title: "भेड़ें और भेड़िये (हरिशंकर परसाई)", topics: ["व्यंग्य", "प्रतीक", "उद्देश्य"], pages: 2 },
      { section: "साहित्य सागर: कहानी", title: "दो कलाकार (मन्नू भंडारी)", topics: ["अरुणा और चित्रा", "कला और सेवा", "उद्देश्य"], pages: 2 },
      { section: "साहित्य सागर: कविता", title: "सूर के पद (सूरदास)", topics: ["भावार्थ", "भक्ति भाव"], pages: 2 },
      { section: "साहित्य सागर: कविता", title: "विनय के पद (तुलसीदास)", topics: ["भावार्थ", "भक्ति भाव"], pages: 2 },
      { section: "साहित्य सागर: कविता", title: "भिक्षुक (सूर्यकांत त्रिपाठी 'निराला')", topics: ["भावार्थ", "करुणा"], pages: 2 },
      { section: "साहित्य सागर: कविता", title: "चलना हमारा काम है (शिवमंगल सिंह 'सुमन')", topics: ["भावार्थ", "प्रेरणा"], pages: 2 },
      { section: "साहित्य सागर: कविता", title: "मातृ मंदिर की ओर (सुभद्रा कुमारी चौहान)", topics: ["भावार्थ", "देशभक्ति"], pages: 2 },
      { section: "उपन्यास", title: "नया रास्ता (सुषमा अग्रवाल), सर्ग 14–26", topics: ["कथानक", "मीनू का चरित्र", "दहेज की समस्या"], pages: 6, caveat: "Only two of Sahitya Sagar, Naya Raasta and Ekanki Sanchay are offered. Disable the one the school does not teach." },
      { section: "एकांकी संचय", title: "सूखी डाली (उपेंद्रनाथ 'अश्क')", topics: ["कथानक", "दादा मूलराज", "संयुक्त परिवार"], pages: 2, caveat: "Only two of the three Hindi books are offered." },
      { section: "एकांकी संचय", title: "महाभारत की एक साँझ (भारत भूषण अग्रवाल)", topics: ["कथानक", "दुर्योधन और युधिष्ठिर", "उद्देश्य"], pages: 2, caveat: "Only two of the three Hindi books are offered." },
      { section: "एकांकी संचय", title: "दीपदान (रामकुमार वर्मा)", topics: ["कथानक", "पन्ना धाय", "त्याग"], pages: 2, caveat: "Only two of the three Hindi books are offered." },
    ],
  },
  {
    id: "phy",
    name: "Physics",
    paper: "SCIENCE Paper 1",
    examAt: at("2027-03-08"),
    examMinutes: 120,
    chapters: [
      { title: "Force", topics: ["Turning effect and moment of force", "Couple", "Equilibrium and principle of moments", "Centre of gravity", "Uniform circular motion"] },
      { title: "Work, Energy and Power", topics: ["Work and its units", "Power", "Kinetic and potential energy", "Conservation of energy", "Energy conversions"] },
      { title: "Machines", topics: ["MA, VR and efficiency", "Levers (three classes)", "Single fixed and movable pulley", "Block and tackle"] },
      { title: "Refraction of Light at Plane Surfaces", topics: ["Laws of refraction", "Refractive index", "Real and apparent depth", "Prism and deviation", "Critical angle and total internal reflection"] },
      { title: "Refraction through a Lens", topics: ["Convex and concave lenses", "Ray diagrams", "Lens formula and magnification", "Power of a lens", "Uses of lenses"], pages: 6 },
      { title: "Spectrum", topics: ["Dispersion by a prism", "Electromagnetic spectrum", "Scattering of light"] },
      { title: "Sound", topics: ["Reflection and echo", "Natural and forced vibrations", "Resonance", "Loudness, pitch and quality", "Noise pollution"] },
      { title: "Current Electricity", topics: ["Ohm's law", "Resistance and resistivity", "Series and parallel combinations", "EMF and internal resistance", "Electrical energy and power"], pages: 6 },
      { title: "Household Circuits", topics: ["Ring main system", "Fuse and MCB", "Switches and earthing", "Three-pin plug and colour coding"] },
      { title: "Electromagnetism", topics: ["Magnetic field of a current", "Solenoid and electromagnet", "Force on a current-carrying conductor", "DC motor", "Electromagnetic induction", "AC generator and transformer"], pages: 6 },
      { title: "Calorimetry", topics: ["Heat capacity and specific heat capacity", "Principle of method of mixtures", "Latent heat", "Natural phenomena (sea breeze, ice)"] },
      { title: "Radioactivity", topics: ["Structure of the nucleus", "Alpha, beta and gamma radiation", "Changes in the nucleus", "Nuclear fission and fusion", "Background radiation and safety"] },
    ],
  },
  {
    id: "chem",
    name: "Chemistry",
    paper: "SCIENCE Paper 2",
    examAt: at("2027-03-12"),
    examMinutes: 120,
    chapters: [
      { title: "Periodic Table, Periodic Properties and Variations", topics: ["Modern periodic table", "Atomic size", "Ionisation potential", "Electron affinity", "Electronegativity", "Metallic character"] },
      { title: "Chemical Bonding", topics: ["Electrovalent bond", "Covalent bond", "Coordinate bond", "Properties of ionic and covalent compounds"] },
      { title: "Acids, Bases and Salts", topics: ["Acids and bases", "pH scale", "Types of salts", "Preparation of salts"] },
      { title: "Analytical Chemistry", topics: ["Action of NaOH and NH₄OH on salt solutions", "Colour of precipitates", "Amphoteric oxides and hydroxides"] },
      { title: "Mole Concept and Stoichiometry", topics: ["Gay-Lussac's law", "Avogadro's law", "Mole and molar volume", "Vapour density", "Empirical and molecular formula", "Calculations from equations"], pages: 6 },
      { title: "Electrolysis", topics: ["Electrolytes", "Electrochemical series", "Electrolysis of molten lead bromide", "Acidified water and copper sulphate", "Electroplating and refining"] },
      { title: "Metallurgy", topics: ["Occurrence of metals", "Extraction of aluminium", "Alloys", "Activity series"] },
      { section: "Study of Compounds", title: "Hydrogen Chloride", topics: ["Preparation", "Properties", "Tests"] },
      { section: "Study of Compounds", title: "Ammonia", topics: ["Laboratory preparation", "Haber's process", "Properties", "Uses"] },
      { section: "Study of Compounds", title: "Nitric Acid", topics: ["Laboratory preparation", "Ostwald's process", "Properties"] },
      { section: "Study of Compounds", title: "Sulphuric Acid", topics: ["Contact process", "Properties as acid, oxidising and dehydrating agent"] },
      { title: "Organic Chemistry", topics: ["Homologous series", "Isomerism", "IUPAC nomenclature", "Alkanes, alkenes and alkynes", "Alcohols (ethanol)", "Carboxylic acids (acetic acid)"], pages: 6 },
    ],
  },
  {
    id: "bio",
    name: "Biology",
    paper: "SCIENCE Paper 3",
    examAt: at("2027-03-15"),
    examMinutes: 120,
    chapters: [
      { title: "Cell Cycle, Cell Division and Structure of Chromosomes", topics: ["Cell cycle", "Mitosis", "Meiosis", "Structure of chromosomes"] },
      { title: "Genetics", topics: ["Mendel's laws", "Monohybrid and dihybrid crosses", "Sex determination", "Sex-linked inheritance"] },
      { title: "Absorption by Roots", topics: ["Diffusion and osmosis", "Active transport", "Root pressure", "Ascent of sap"] },
      { title: "Transpiration", topics: ["Types of transpiration", "Factors affecting transpiration", "Significance", "Experiments"] },
      { title: "Photosynthesis", topics: ["Light and dark reactions", "Factors affecting photosynthesis", "Experiments", "Carbon cycle"] },
      { title: "Chemical Coordination in Plants", topics: ["Tropisms", "Plant hormones"], pages: 2 },
      { title: "Circulatory System", topics: ["Blood and its components", "Structure of the heart", "Cardiac cycle", "Blood vessels", "Lymphatic system"], pages: 6 },
      { title: "Excretory System", topics: ["Structure of the kidney", "Nephron", "Urine formation", "Osmoregulation"] },
      { title: "Nervous System", topics: ["Neuron", "Brain and spinal cord", "Reflex action"] },
      { title: "Sense Organs", topics: ["Structure of the eye", "Defects of vision", "Structure of the ear", "Hearing and balance"] },
      { title: "Endocrine System", topics: ["Endocrine glands", "Hormones and their effects", "Feedback control"] },
      { title: "The Reproductive System", topics: ["Male and female reproductive organs", "Menstrual cycle", "Fertilisation and development"] },
      { title: "Human Population", topics: ["Population growth", "Population control"], pages: 2 },
      { title: "Human Evolution", topics: ["Theories of evolution", "Evidence of evolution"], pages: 2, caveat: "Check that this chapter is in the school's 2027 syllabus." },
      { title: "Pollution", topics: ["Air pollution", "Water pollution", "Soil pollution", "Radiation and noise", "Control measures"] },
    ],
  },
  {
    id: "comp",
    name: "Computer Applications",
    paper: "Group III Elective (Section A)",
    examAt: at("2027-03-17"),
    examMinutes: 120,
    chapters: [
      { title: "Revision of Class IX", topics: ["OOP principles", "Values, types and operators", "Input in Java", "Mathematical library methods", "Conditional constructs", "Iterative and nested loops"], pages: 6 },
      { title: "Class as the Basis of All Computation", topics: ["Objects and classes", "Data members and methods", "Creating objects"] },
      { title: "User-defined Methods", topics: ["Method definition and call", "Pure and impure methods", "Call by value and reference", "Method overloading", "Static and non-static methods"] },
      { title: "Constructors", topics: ["Default constructor", "Parameterised constructor", "Constructor overloading"] },
      { title: "Library Classes", topics: ["Wrapper classes", "Autoboxing and unboxing", "Character class methods"] },
      { title: "Encapsulation", topics: ["Access specifiers", "Scope of variables"], pages: 2 },
      { title: "Arrays", topics: ["Single-dimensional arrays", "Double-dimensional arrays", "Linear and binary search", "Bubble and selection sort"], pages: 6 },
      { title: "String Handling", topics: ["String methods", "String programs", "Character manipulation"], pages: 6 },
    ],
  },
];
