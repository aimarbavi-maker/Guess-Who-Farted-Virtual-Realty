using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A ripped arm or head the teacher threw: the first student it hits hard counts as a ruler hit
    /// (knocked out during the fury). Added when the piece leaves the teacher's claw.
    /// </summary>
    public class ThrownLimb : MonoBehaviour
    {
        public StudentIdentity owner; // the student it came from: hitting them back does not count
        bool used;

        void OnCollisionEnter(Collision c)
        {
            if (used || c.relativeVelocity.magnitude < 2f) return;
            var student = c.collider.GetComponentInParent<StudentIdentity>();
            var gm = GameManager.Instance;
            if (student == null || student == owner || student.isPlayer || student.IsOut || gm == null) return;
            used = true;
            Sfx.PlayAt(Sfx.Squish, c.contacts[0].point, 1f);
            if (FuryMode.Active) student.KnockOut(c.contacts[0].point);
            else gm.TeacherHit(student);
        }
    }
}
