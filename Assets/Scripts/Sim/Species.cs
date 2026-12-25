// 낚이는 것 65종. 순서가 모델 파일 번호(fish00~)와 작은 그림 순서와 같다.
namespace Haedamho.Sim
{
    public class Species
    {
        public readonly string name;
        public readonly int grade, only, kind;   // only: 전용 낚시터, kind: 0 물고기 1 해양생물 2 쓰레기
        public readonly float min, max, price;
        public readonly bool sit;                // 수족관 바닥에 앉는다
        public bool IsFish { get { return kind == 0; } }
        public bool IsSea { get { return kind == 1; } }
        public bool IsTrash { get { return kind == 2; } }

        public Species(string name, int grade, float min, float max, float price, int only, int kind, bool sit)
        {
            this.name = name; this.grade = grade; this.min = min; this.max = max; this.price = price; this.only = only; this.kind = kind; this.sit = sit;
        }

        public static readonly Species[] All =
        {
            new Species("멸치", 1, 5, 15, 1.6f, 0, 0, false),
            new Species("망둑어", 1, 8, 25, 1.1f, 0, 0, false),
            new Species("정어리", 1, 10, 25, 1f, 0, 0, false),
            new Species("전갱이", 1, 12, 40, 0.8f, 0, 0, false),
            new Species("전어", 1, 12, 30, 0.9f, 0, 0, false),
            new Species("학꽁치", 1, 15, 40, 0.7f, 1, 0, false),
            new Species("볼락", 2, 12, 35, 1.3f, 0, 0, false),
            new Species("노래미", 2, 15, 40, 1.1f, 0, 0, false),
            new Species("가자미", 2, 15, 45, 1.1f, 0, 0, false),
            new Species("우럭", 2, 18, 50, 1f, 0, 0, false),
            new Species("고등어", 2, 20, 50, 0.9f, 0, 0, false),
            new Species("숭어", 2, 25, 80, 0.7f, 0, 0, false),
            new Species("쏨뱅이", 2, 12, 35, 1.3f, 2, 0, false),
            new Species("벵에돔", 3, 18, 55, 1.5f, 0, 0, false),
            new Species("감성돔", 3, 20, 65, 1.3f, 0, 0, false),
            new Species("광어", 3, 30, 100, 0.9f, 0, 0, false),
            new Species("농어", 3, 30, 100, 0.9f, 0, 0, false),
            new Species("삼치", 3, 40, 100, 0.9f, 0, 0, false),
            new Species("갈치", 3, 50, 150, 0.7f, 0, 0, false),
            new Species("자주복", 3, 30, 70, 1.1f, 3, 0, false),
            new Species("파랑비늘돔", 3, 30, 80, 1.1f, 5, 0, false),
            new Species("참돔", 4, 30, 100, 1.1f, 0, 0, false),
            new Species("대구", 4, 40, 110, 1f, 0, 0, false),
            new Species("민어", 4, 40, 120, 0.9f, 0, 0, false),
            new Species("방어", 4, 50, 120, 0.9f, 0, 0, false),
            new Species("부시리", 4, 60, 150, 0.8f, 0, 0, false),
            new Species("점농어", 4, 50, 120, 0.9f, 3, 0, false),
            new Species("달고기", 4, 30, 70, 1.3f, 4, 0, false),
            new Species("날치", 4, 20, 45, 1.8f, 7, 0, false),
            new Species("돌돔", 5, 30, 80, 1.9f, 0, 0, false),
            new Species("자바리", 5, 50, 130, 1.3f, 0, 0, false),
            new Species("잿방어", 5, 60, 180, 1.1f, 0, 0, false),
            new Species("참다랑어", 5, 100, 280, 0.7f, 0, 0, false),
            new Species("줄전갱이", 5, 60, 160, 1.1f, 5, 0, false),
            new Species("대왕바리", 5, 100, 250, 0.8f, 6, 0, false),
            new Species("그린란드넙치", 5, 50, 120, 1.3f, 8, 0, false),
            new Species("심해아귀", 5, 30, 120, 1.5f, 9, 0, false),
            new Species("만새기", 6, 50, 180, 1.5f, 0, 0, false),
            new Species("황다랑어", 6, 60, 200, 1.3f, 0, 0, false),
            new Species("돛새치", 6, 150, 300, 0.9f, 0, 0, false),
            new Species("청새치", 6, 150, 400, 0.8f, 0, 0, false),
            new Species("백새치", 6, 150, 280, 0.9f, 7, 0, false),
            new Species("실러캔스", 7, 100, 200, 1.3f, 0, 0, false),
            new Species("개복치", 7, 100, 300, 1.1f, 0, 0, false),
            new Species("산갈치", 7, 200, 600, 0.7f, 0, 0, false),
            new Species("펠리컨장어", 7, 60, 160, 1.7f, 9, 0, false),
            new Species("황금 참다랑어", 8, 200, 400, 1.5f, 0, 0, false),
            new Species("백룡갈치", 8, 300, 800, 1f, 0, 0, false),
            new Species("심해의 군주", 8, 400, 1000, 0.8f, 0, 0, false),
            new Species("미역", 1, 10, 40, 0.8f, 0, 1, true),
            new Species("파래", 1, 5, 20, 1.3f, 0, 1, true),
            new Species("불가사리", 1, 5, 20, 1.3f, 0, 1, true),
            new Species("다시마", 2, 20, 60, 0.9f, 0, 1, true),
            new Species("꽃게", 2, 8, 20, 1.9f, 0, 1, true),
            new Species("문어", 3, 40, 120, 0.8f, 0, 1, true),
            new Species("소라", 3, 6, 15, 3.7f, 0, 1, true),
            new Species("무늬오징어", 4, 15, 50, 1.9f, 0, 1, false),
            new Species("대왕오징어", 5, 100, 300, 0.7f, 0, 1, false),
            new Species("대왕문어", 6, 100, 300, 1f, 0, 1, true),
            new Species("심해해파리", 7, 50, 200, 1.6f, 0, 1, false),
            new Species("빈 캔", 0, 0, 0, 1f, 0, 2, true),
            new Species("페트병", 0, 0, 0, 1f, 0, 2, true),
            new Species("장화", 0, 0, 0, 1f, 0, 2, true),
            new Species("폐그물", 0, 0, 0, 1f, 0, 2, true),
            new Species("유리병 편지", 0, 0, 0, 1f, 0, 2, true),
        };
    }
}
