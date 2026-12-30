using System.Collections.Generic;
using AnimalCompany.API;

namespace AnimalCompany.AvatarSystem
{
	public static class AvatarSystemSettings
	{
		public static readonly Dictionary<AvatarRawBodyPartType, string> FALLBACK_BODY_PART_ITEM_IDS = new Dictionary<AvatarRawBodyPartType, string>
		{
			{ AvatarRawBodyPartType.Head, "bp_head_gorilla" },
			{ AvatarRawBodyPartType.Eye_L, "bp_eye_gorilla" },
			{ AvatarRawBodyPartType.Eye_R, "bp_eye_gorilla" },
			{ AvatarRawBodyPartType.Torso, "bp_torso_gorilla" },
			{ AvatarRawBodyPartType.Arm_L, "bp_arm_l_gorilla" },
			{ AvatarRawBodyPartType.Arm_R, "bp_arm_r_gorilla" },
			{ AvatarRawBodyPartType.Butt, "bp_butt_gorilla" },
			{ AvatarRawBodyPartType.Tail, null }
		};

		public static readonly Dictionary<AvatarRawBodyPartType, ApiAvatarItemType> BODY_PART_TYPE_TO_ITEM_TYPE = new Dictionary<AvatarRawBodyPartType, ApiAvatarItemType>
		{
			{ AvatarRawBodyPartType.Head, ApiAvatarItemType.BodyPart_Head },
			{ AvatarRawBodyPartType.Eye_L, ApiAvatarItemType.BodyPart_Eye },
			{ AvatarRawBodyPartType.Eye_R, ApiAvatarItemType.BodyPart_Eye },
			{ AvatarRawBodyPartType.Torso, ApiAvatarItemType.BodyPart_Torso },
			{ AvatarRawBodyPartType.Arm_L, ApiAvatarItemType.BodyPart_ArmLeft },
			{ AvatarRawBodyPartType.Arm_R, ApiAvatarItemType.BodyPart_ArmRight },
			{ AvatarRawBodyPartType.Butt, ApiAvatarItemType.BodyPart_Butt },
			{ AvatarRawBodyPartType.Tail, ApiAvatarItemType.BodyPart_Tail }
		};

		public static readonly Dictionary<AvatarRawBodyPartType, AvatarBodyBones[]> BONES_BY_BODY_PART = new Dictionary<AvatarRawBodyPartType, AvatarBodyBones[]>
		{
			{ AvatarRawBodyPartType.Head, new AvatarBodyBones[] { AvatarBodyBones.Head } },
			{ AvatarRawBodyPartType.Eye_L, new AvatarBodyBones[0] },
			{ AvatarRawBodyPartType.Eye_R, new AvatarBodyBones[0] },
			{ AvatarRawBodyPartType.Torso, new AvatarBodyBones[] { AvatarBodyBones.Spine } },
			{ AvatarRawBodyPartType.Arm_L, new AvatarBodyBones[] { AvatarBodyBones.Arm_L, AvatarBodyBones.Arm_Lower_L, AvatarBodyBones.Hand_L, AvatarBodyBones.Thumb_1_L, AvatarBodyBones.Thumb_2_L, AvatarBodyBones.Thumb_End_L, AvatarBodyBones.Index_1_L, AvatarBodyBones.Index_2_L, AvatarBodyBones.Index_End_L, AvatarBodyBones.Pinky_1_L, AvatarBodyBones.Pinky_2_L, AvatarBodyBones.Pinky_End_L } },
			{ AvatarRawBodyPartType.Arm_R, new AvatarBodyBones[] { AvatarBodyBones.Arm_R, AvatarBodyBones.Arm_Lower_R, AvatarBodyBones.Hand_R, AvatarBodyBones.Thumb_1_R, AvatarBodyBones.Thumb_2_R, AvatarBodyBones.Thumb_End_R, AvatarBodyBones.Index_1_R, AvatarBodyBones.Index_2_R, AvatarBodyBones.Index_End_R, AvatarBodyBones.Pinky_1_R, AvatarBodyBones.Pinky_2_R, AvatarBodyBones.Pinky_End_R } },
			{ AvatarRawBodyPartType.Butt, new AvatarBodyBones[] { AvatarBodyBones.Butt_L, AvatarBodyBones.Butt_R } },
			{ AvatarRawBodyPartType.Tail, new AvatarBodyBones[0] }
		};

		public static readonly Dictionary<AvatarRawBodyPartType, AvatarAttachmentPointType[]> ATTACHMENT_POINTS_BY_BODY_PART = new Dictionary<AvatarRawBodyPartType, AvatarAttachmentPointType[]>
		{
			{ AvatarRawBodyPartType.Head, new AvatarAttachmentPointType[] { AvatarAttachmentPointType.Head, AvatarAttachmentPointType.Face, AvatarAttachmentPointType.Eyebrow_L, AvatarAttachmentPointType.Eyebrow_R, AvatarAttachmentPointType.Mustache, AvatarAttachmentPointType.Chin, AvatarAttachmentPointType.Ear_L, AvatarAttachmentPointType.Ear_R } },
			{ AvatarRawBodyPartType.Torso, new AvatarAttachmentPointType[] { AvatarAttachmentPointType.Shoulder_L, AvatarAttachmentPointType.Shoulder_R, AvatarAttachmentPointType.Tail } },
			{ AvatarRawBodyPartType.Arm_L, new AvatarAttachmentPointType[0] },
			{ AvatarRawBodyPartType.Arm_R, new AvatarAttachmentPointType[0] },
			{ AvatarRawBodyPartType.Eye_L, new AvatarAttachmentPointType[0] },
			{ AvatarRawBodyPartType.Eye_R, new AvatarAttachmentPointType[0] },
			{ AvatarRawBodyPartType.Butt, new AvatarAttachmentPointType[0] },
			{ AvatarRawBodyPartType.Tail, new AvatarAttachmentPointType[0] }
		};

		public const int NUM_AVATAR_BODY_PARTS = 8;

		public static readonly Dictionary<AvatarRawBodyPartType, int[]> CAGE_INDICES_BY_BODY_PART = new Dictionary<AvatarRawBodyPartType, int[]>
		{
			{ AvatarRawBodyPartType.Head, new int[]
			{
				0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23,
				24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
				48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71,
				72, 73, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 94, 95,
				96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116, 117, 118, 119,
				120, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134, 135, 136, 137, 138, 139, 140, 141, 142, 143,
				144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160, 161, 162, 163, 164, 165, 168, 169,
				293, 294, 295, 296, 376, 377, 378, 430, 431, 432, 433, 434, 435, 436, 437, 438, 439, 440, 441, 442, 443, 444, 445, 446,
				447, 448, 449, 450, 451, 452, 453, 454, 455, 456, 457, 458, 459, 460, 461, 462, 463, 464, 465, 466, 467, 468, 469, 470,
				471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 486, 487, 488, 489, 490, 491, 492, 493, 494,
				495, 496, 497, 498, 499, 500, 501, 502, 503, 504, 505, 506, 507, 508, 509, 510, 511, 512, 513, 514, 515, 516, 517, 518,
				519, 520, 521, 522, 523, 524, 525, 526, 527, 528, 529, 530, 531, 532, 533, 534, 535, 536, 537, 538, 539, 540, 541, 542,
				543, 544, 545, 546, 547, 548, 549, 550, 551, 552, 553, 554, 555, 556, 557, 558, 559, 560, 561, 562, 563, 564, 565, 566,
				685, 686, 687, 688, 768, 769, 770
			} },
			{ AvatarRawBodyPartType.Eye_L, new int[0] },
			{ AvatarRawBodyPartType.Eye_R, new int[0] },
			{ AvatarRawBodyPartType.Torso, new int[]
			{
				167, 168, 169, 170, 171, 172, 173, 174, 222, 223, 231, 232, 248, 253, 274, 276, 278, 280, 281, 282, 283, 284, 285, 286,
				287, 288, 289, 290, 291, 292, 293, 294, 295, 296, 297, 298, 299, 300, 343, 344, 345, 346, 347, 348, 349, 350, 376, 377,
				378, 379, 401, 402, 403, 404, 405, 406, 407, 408, 409, 410, 614, 615, 623, 624, 640, 645, 666, 668, 670, 672, 673, 674,
				675, 676, 677, 678, 679, 680, 681, 682, 683, 684, 685, 686, 687, 688, 689, 690, 691, 692, 735, 736, 737, 738, 739, 740,
				741, 742, 768, 769, 770, 789, 790, 791, 792, 793, 794, 795, 796
			} },
			{ AvatarRawBodyPartType.Arm_L, new int[]
			{
				567, 568, 569, 570, 571, 572, 573, 574, 575, 576, 577, 578, 579, 580, 581, 582, 583, 584, 585, 586, 587, 588, 589, 590,
				591, 592, 593, 594, 595, 596, 597, 598, 599, 600, 601, 602, 603, 604, 605, 606, 607, 608, 609, 610, 611, 612, 613, 614,
				615, 616, 617, 618, 619, 620, 621, 622, 623, 624, 625, 626, 627, 628, 629, 630, 631, 632, 633, 634, 635, 636, 637, 638,
				639, 640, 641, 642, 643, 644, 645, 646, 647, 648, 649, 650, 651, 652, 653, 654, 655, 656, 657, 658, 659, 660, 661, 662,
				663, 664, 665, 666, 667, 668, 669, 670, 671, 672, 693, 694, 695, 696, 697, 698, 699, 700, 701, 702, 703, 704, 705, 706,
				707, 708, 709, 710, 711, 712, 713, 714, 715, 716, 717, 718, 719, 720, 721, 722, 723, 724, 725, 726, 727, 728, 729, 730,
				731, 732, 733, 734, 743, 744, 745, 746, 747, 748, 749, 750, 751, 752, 753, 754, 755, 756, 757, 758, 759, 760, 761, 762,
				763, 764, 765, 766, 767, 771, 772, 773, 774, 775, 776, 777, 778, 779, 780
			} },
			{ AvatarRawBodyPartType.Arm_R, new int[]
			{
				175, 176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196, 197, 198,
				199, 200, 201, 202, 203, 204, 205, 206, 207, 208, 209, 210, 211, 212, 213, 214, 215, 216, 217, 218, 219, 220, 221, 222,
				223, 224, 225, 226, 227, 228, 229, 230, 231, 232, 233, 234, 235, 236, 237, 238, 239, 240, 241, 242, 243, 244, 245, 246,
				247, 248, 249, 250, 251, 252, 253, 254, 255, 256, 257, 258, 259, 260, 261, 262, 263, 264, 265, 266, 267, 268, 269, 270,
				271, 272, 273, 274, 275, 276, 277, 278, 279, 280, 301, 302, 303, 304, 305, 306, 307, 308, 309, 310, 311, 312, 313, 314,
				315, 316, 317, 318, 319, 320, 321, 322, 323, 324, 325, 326, 327, 328, 329, 330, 331, 332, 333, 334, 335, 336, 337, 338,
				339, 340, 341, 342, 351, 352, 353, 354, 355, 356, 357, 358, 359, 360, 361, 362, 363, 364, 365, 366, 367, 368, 369, 370,
				371, 372, 373, 374, 375, 381, 382, 383, 384, 385, 386, 387, 388, 389, 390
			} },
			{ AvatarRawBodyPartType.Butt, new int[]
			{
				166, 170, 172, 283, 284, 345, 346, 347, 348, 349, 350, 380, 391, 392, 393, 394, 395, 396, 397, 398, 399, 400, 411, 412,
				413, 414, 415, 416, 417, 418, 419, 420, 421, 422, 423, 424, 425, 426, 427, 428, 429, 675, 676, 737, 738, 739, 740, 741,
				742, 781, 782, 783, 784, 785, 786, 787, 788, 797, 798, 799, 800, 801, 802, 803, 804, 805, 806, 807, 808, 809, 810, 811,
				812
			} },
			{ AvatarRawBodyPartType.Tail, new int[0] }
		};

		public static readonly int[] BUTT_CAGE_EDGE_INDICES = new int[] { 391, 392, 393, 394, 395, 396, 397, 398, 399, 400, 781, 782, 783, 784, 785, 786, 787, 788 };

		public static readonly int[] HEAD_CAGE_EDGE_INDICES = new int[] { 169, 294, 295, 296, 376, 377, 378, 686, 687, 688, 768, 769, 770 };

		public static readonly int[] ARM_L_CAGE_EDGE_INDICES = new int[] { 614, 615, 623, 624, 640, 645, 666, 670, 672 };

		public static readonly int[] ARM_R_CAGE_EDGE_INDICES = new int[] { 222, 223, 231, 232, 248, 253, 274, 278, 280 };
	}
}
