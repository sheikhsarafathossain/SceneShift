export function IridescentBackdrop() {
  return (
    <div
      aria-hidden="true"
      className="pointer-events-none fixed inset-0 -z-10 overflow-hidden"
    >
      <div className="absolute -top-36 -left-24 h-[34rem] w-[34rem] rounded-full bg-gradient-to-br from-sky-300/45 via-cyan-200/35 to-indigo-300/30 blur-3xl" />
      <div className="absolute top-1/4 -right-28 h-[32rem] w-[32rem] rounded-full bg-gradient-to-bl from-fuchsia-200/45 via-rose-200/35 to-amber-200/35 blur-3xl" />
      <div className="absolute -bottom-32 left-1/3 h-[30rem] w-[36rem] rounded-full bg-gradient-to-tr from-emerald-200/35 via-sky-200/35 to-violet-200/40 blur-3xl" />
    </div>
  );
}
