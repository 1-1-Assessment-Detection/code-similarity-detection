import dayBase from '../assets/day-base.svg';
import dayCloud from '../assets/day-cloud.svg';
import dayDisplay from '../assets/day-display.svg';
import dayPlant from '../assets/day-plant.svg';
import dayShadow from '../assets/day-shadow.svg';
import daySun from '../assets/day-sun.svg';
import nightBase from '../assets/night-base.svg';
import nightDisplay from '../assets/night-display.svg';
import nightMoon from '../assets/night-moon.svg';
import nightPlant from '../assets/night-plant.svg';
import nightShadow from '../assets/night-shadow.svg';
import nightStars from '../assets/night-stars.svg';

export default function SidebarIllustration() {
  return (
    <div className="sidebar-visual" aria-hidden="true">
      <div className="daylight-illustration">
        <img className="day-shadow" src={dayShadow} alt="" />
        <img className="day-sun" src={daySun} alt="" />
        <img className="day-cloud" src={dayCloud} alt="" />
        <img className="day-plant" src={dayPlant} alt="" />
        <img className="day-display" src={dayDisplay} alt="" />
        <img className="day-base" src={dayBase} alt="" />
      </div>
      <div className="moonlight-illustration">
        <img className="night-shadow" src={nightShadow} alt="" />
        <img className="night-moon" src={nightMoon} alt="" />
        <img className="night-stars" src={nightStars} alt="" />
        <img className="night-plant" src={nightPlant} alt="" />
        <img className="night-display" src={nightDisplay} alt="" />
        <img className="night-base" src={nightBase} alt="" />
      </div>
    </div>
  );
}
