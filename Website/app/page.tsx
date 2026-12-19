import Nav from '@/components/sections/Nav';
import Opening from '@/components/sections/Opening';
import Motivation from '@/components/sections/Motivation';
import Words from '@/components/sections/Words';
import Course from '@/components/sections/Course';
import Founder from '@/components/sections/Founder';
import Live from '@/components/sections/Live';
import Teams from '@/components/sections/Teams';
import Faq from '@/components/sections/Faq';
import Journal from '@/components/sections/Journal';
import Contact from '@/components/sections/Contact';
import Footer from '@/components/sections/Footer';
import Motion from '@/components/Motion';

export default function Page() {
  return (
    <>
      <Nav />
      <main>
        <Opening />
        <Motivation />
        <Words />
        <Course />
        <Founder />
        <Live />
        <Teams />
        <Faq />
        <Journal />
        <Contact />
      </main>
      <Footer />
      <Motion />
    </>
  );
}
